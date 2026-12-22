// =====================================================================
// SERVIÇO DE IMPORTAÇÃO: arquivo → propostas para a tela de revisão.
//
//   OFX ............ leitor próprio (exato, sem IA)
//   CSV / Excel .... mapeamento de colunas por nome; IA só se não reconhecer
//   PDF ............ texto por página (PdfPig) → IA → lançamentos
//   Imagem/escaneado OCR local (Tesseract) → IA → lançamentos
//
// Nada é gravado aqui. O arquivo é lido da memória e descartado; o log
// registra só o formato e a quantidade de lançamentos.
// =====================================================================

using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Abstractions;
using MyFinance.Application.Common;
using MyFinance.Application.Proposals.Dtos;
using MyFinance.Application.StatementImport.Dtos;
using MyFinance.Application.StatementImport.Readers;
using MyFinance.Domain.Transactions;

namespace MyFinance.Application.StatementImport;

public class ServicoDeImportacao(
    IAppDbContext db,
    ExtratorPorIA ia,
    ILeitorDePlanilha planilha,
    ILeitorDePdf leitorDePdf,
    IOcr ocr,
    TimeProvider relogio,
    ILogger<ServicoDeImportacao> log)
{
    public const long TamanhoMaximo = 10 * 1024 * 1024;

    private static readonly string[] Imagens = [".png", ".jpg", ".jpeg", ".webp", ".tif", ".tiff", ".bmp"];

    /// <param name="aba">"receita" ou "despesa": de qual aba a importação foi aberta (opcional).</param>
    public async Task<ResultadoDaImportacao> ImportarAsync(string nomeDoArquivo, byte[] bytes, CancellationToken ct, string? aba = null)
    {
        var receitas = aba == "receita";
        if (bytes.Length == 0) throw new ArquivoInvalidoException("O arquivo está vazio.");
        var extensao = Path.GetExtension(nomeDoArquivo).ToLowerInvariant();

        var existentes = await db.Transactions.AsNoTracking()
            .Select(t => new { t.Description, t.Category, t.Date, t.Amount, t.Impressao })
            .ToListAsync(ct);
        var categorias = existentes.Select(e => e.Category).Where(c => !string.IsNullOrWhiteSpace(c))
            .GroupBy(c => c!).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();
        var hoje = DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);

        var leitura = extensao switch
        {
            ".ofx" => LeitorOfx.Ler(bytes),
            ".csv" or ".txt" => await TabelaAsync(LeitorDeTabela.LinhasDoCsv(bytes), "csv", receitas, ct),
            ".xlsx" or ".xlsm" => await TabelaAsync(planilha.LinhasDoExcel(bytes), "excel", receitas, ct),
            ".xls" => throw new ArquivoInvalidoException("O formato .xls antigo não é suportado. Abra no Excel ou LibreOffice e salve como .xlsx."),
            ".pdf" => await PdfAsync(bytes, hoje.Year, categorias, ct),
            _ when Imagens.Contains(extensao) => await ImagemAsync(bytes, hoje.Year, categorias, ct),
            _ => throw new ArquivoInvalidoException("Formato não suportado. Use OFX, CSV, Excel (.xlsx), PDF ou imagem (PNG/JPG)."),
        };

        // ---------- lançamentos → propostas ----------
        var categorizador = new Categorizador(existentes.Select(e => (e.Description, e.Category)));
        var impressoes = existentes.Where(e => e.Impressao is not null).Select(e => e.Impressao!).ToHashSet();
        var porValor = existentes.ToLookup(e => Math.Abs(e.Amount));
        var avisos = new List<string>(leitura.Avisos);
        var propostas = new List<Proposta>();
        var futuras = 0;

        foreach (var l in leitura.Lancamentos)
        {
            var data = l.Data;
            if (DateOnly.FromDateTime(data) > hoje)
            {
                // fatura de dezembro lida em janeiro: o ano provável errou por um
                if (leitura.Origem is "pdf-texto" or "ocr" && DateOnly.FromDateTime(data.AddYears(-1)) <= hoje) data = data.AddYears(-1);
                else { futuras++; continue; }
            }

            var valor = Math.Abs(l.Valor);
            var duplicada = impressoes.Contains(Impressao.Calcular(data, valor, l.Descricao))
                || porValor[valor].Any(e => Math.Abs((e.Date.Date - data.Date).TotalDays) <= 1);

            propostas.Add(new Proposta(
                Acoes.Criar, Entidades.Transacao, null,
                new DadosDaTransacao(
                    l.Descricao, valor, data,
                    l.Valor > 0 ? TransactionType.Income : TransactionType.Expense,
                    l.Categoria ?? categorizador.Categorizar(l.Descricao, l.Valor)),
                null,
                Motivo(leitura.Origem),
                duplicada,
                "importacao"));
        }

        if (futuras > 0) avisos.Add($"{futuras} lançamento(s) com data futura foram ignorados (parcelas ou agendamentos).");
        var repetidas = propostas.Count(p => p.Duplicada);
        if (repetidas > 0) avisos.Add($"{repetidas} lançamento(s) já parecem existir no banco e vieram desmarcados.");
        if (propostas.Count == 0) avisos.Add("Não encontrei lançamentos neste arquivo.");

        log.LogInformation("Importação {Origem}: {Quantidade} lançamento(s), {Duplicadas} duplicado(s)",
            leitura.Origem, propostas.Count, repetidas);
        return new(propostas.OrderBy(p => p.Transacao!.Data).ToList(), avisos, leitura.Origem);
    }

    private async Task<ResultadoDaLeitura> TabelaAsync(List<string[]> linhas, string origem, bool receitas, CancellationToken ct)
    {
        var achado = LeitorDeTabela.Mapear(linhas);
        var avisos = new List<string>();
        if (achado is null)
        {
            if (!ia.Configurado)
                throw new ArquivoInvalidoException("Não reconheci as colunas. Renomeie o cabeçalho para Data, Descrição e Valor e tente de novo.");
            var mapa = await ia.MapearColunasAsync(LeitorDeTabela.Amostra(linhas), ct)
                ?? throw new ArquivoInvalidoException("Não reconheci as colunas. Renomeie o cabeçalho para Data, Descrição e Valor e tente de novo.");
            // o cabeçalho fica logo antes da primeira linha com data válida
            var primeira = linhas.FindIndex(l => mapa.Data < l.Length && Conversao.Data(l[mapa.Data]) is not null);
            achado = (Math.Max(primeira - 1, -1), mapa);
            avisos.Add("As colunas foram identificadas pela IA (só o cabeçalho e 3 linhas foram enviados). Confira na revisão.");
        }
        var (lancamentos, extras) = LeitorDeTabela.Extrair(linhas, achado.Value.Linha, achado.Value.Mapa, receitas);
        avisos.AddRange(extras);
        return new(lancamentos, avisos, origem);
    }

    private async Task<ResultadoDaLeitura> PdfAsync(byte[] pdf, int ano, List<string> categorias, CancellationToken ct)
    {
        ExigirIA();
        var (paginas, avisos) = await leitorDePdf.LerAsync(pdf, ct);
        var lancamentos = new List<LancamentoLido>();
        foreach (var pagina in paginas)
            lancamentos.AddRange(await ia.ExtrairAsync(pagina.Texto, ano, categorias, ct));
        avisos.Add("Os lançamentos foram lidos pela IA. Confira valores e datas antes de adicionar.");
        return new(lancamentos, avisos, paginas.Any(p => p.PorOcr) ? "ocr" : "pdf-texto");
    }

    private async Task<ResultadoDaLeitura> ImagemAsync(byte[] imagem, int ano, List<string> categorias, CancellationToken ct)
    {
        ExigirIA();
        var texto = await ocr.ImagemParaTextoAsync(imagem, ct);
        var lancamentos = await ia.ExtrairAsync(texto, ano, categorias, ct);
        return new(lancamentos, ["Imagem lida por OCR e organizada pela IA. Confira valores e datas antes de adicionar."], "ocr");
    }

    private void ExigirIA()
    {
        if (!ia.Configurado)
            throw new ArquivoInvalidoException("Para ler PDF e imagens é preciso a chave do DeepSeek (dotnet user-secrets set \"DeepSeek:ApiKey\" ...). OFX, CSV e Excel funcionam sem ela.");
    }

    private static string Motivo(string origem) => origem switch
    {
        "ofx" => "Lido do OFX",
        "csv" => "Lido do CSV",
        "excel" => "Lido da planilha",
        "pdf-texto" => "Lido do PDF pela IA",
        _ => "Lido por OCR e IA",
    };
}
