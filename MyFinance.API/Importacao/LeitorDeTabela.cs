// =====================================================================
// CSV e EXCEL: viram uma tabela de textos e passam pelo mesmo mapeamento.
//
//   1. acha a linha de cabeçalho (nas 15 primeiras linhas);
//   2. reconhece as colunas pelo nome (data, valor, descrição, entrada/saída);
//   3. se não reconhecer, pergunta à IA mandando SÓ o cabeçalho e 3 linhas.
// =====================================================================

using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using MyFinance.API.Propostas;

namespace MyFinance.API.Importacao;

/// <summary>Índices das colunas. Valor pode vir numa coluna só ou em crédito + débito.</summary>
public record MapaDeColunas(int Data, int Descricao, int? Valor, int? Credito, int? Debito);

public static class LeitorDeTabela
{
    private static readonly string[] NomesData = ["data", "date", "dt", "data lancamento", "data do lancamento", "data movimento"];
    private static readonly string[] NomesDescricao = ["descricao", "historico", "title", "titulo", "lancamento", "memo", "estabelecimento", "detalhe", "description", "identificacao"];
    private static readonly string[] NomesValor = ["valor", "amount", "value", "quantia", "valor r", "valor rs", "montante"];
    private static readonly string[] NomesCredito = ["credito", "entrada", "entradas", "creditos"];
    private static readonly string[] NomesDebito = ["debito", "saida", "saidas", "debitos"];

    public static List<string[]> LinhasDoCsv(byte[] bytes)
    {
        var texto = Conversao.Texto(bytes);
        var linhas = texto.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 0).ToList();
        if (linhas.Count == 0) throw new ArquivoInvalidoException("O arquivo CSV está vazio.");

        // separador: o que mais aparece nas primeiras linhas
        var amostra = string.Join('\n', linhas.Take(10));
        var separador = new[] { ';', ',', '\t', '|' }.OrderByDescending(s => amostra.Count(c => c == s)).First();
        return linhas.Select(l => Dividir(l, separador)).ToList();
    }

    public static List<string[]> LinhasDoExcel(byte[] bytes)
    {
        try
        {
            using var livro = new XLWorkbook(new MemoryStream(bytes));
            var planilha = livro.Worksheets.First();
            var usadas = planilha.RangeUsed();
            if (usadas is null) throw new ArquivoInvalidoException("A planilha está vazia.");
            return usadas.Rows().Select(r => r.Cells().Select(TextoDaCelula).ToArray()).ToList();
        }
        catch (Exception ex) when (ex is not ArquivoInvalidoException)
        {
            throw new ArquivoInvalidoException("Não consegui abrir esta planilha. Salve como .xlsx e tente de novo.");
        }
    }

    /// <summary>Acha o cabeçalho e as colunas pelo nome. null quando não reconhece.</summary>
    public static (int Linha, MapaDeColunas Mapa)? Mapear(List<string[]> linhas)
    {
        for (var i = 0; i < Math.Min(15, linhas.Count); i++)
        {
            var nomes = linhas[i].Select(Impressao.Normalizar).ToArray();
            int? Achar(string[] candidatos)
            {
                for (var c = 0; c < nomes.Length; c++)
                    if (candidatos.Contains(nomes[c])) return c;
                for (var c = 0; c < nomes.Length; c++)
                    if (candidatos.Any(k => nomes[c].StartsWith(k + " ") || nomes[c] == k)) return c;
                return null;
            }
            var data = Achar(NomesData);
            var descricao = Achar(NomesDescricao);
            var valor = Achar(NomesValor);
            var credito = Achar(NomesCredito);
            var debito = Achar(NomesDebito);
            if (data is not null && descricao is not null && (valor is not null || (credito is not null && debito is not null)))
                return (i, new MapaDeColunas(data.Value, descricao.Value, valor, credito, debito));
        }
        return null;
    }

    /// <summary>Aplica o mapa às linhas abaixo do cabeçalho.</summary>
    /// <param name="receitas">A importação foi aberta pela aba Receitas.</param>
    public static (List<LancamentoLido> Lancamentos, List<string> Avisos) Extrair(
        List<string[]> linhas, int linhaDoCabecalho, MapaDeColunas mapa, bool receitas = false)
    {
        var lancamentos = new List<LancamentoLido>();
        var ignoradas = 0;
        foreach (var linha in linhas.Skip(linhaDoCabecalho + 1))
        {
            string? Coluna(int? i) => i is { } c && c < linha.Length ? linha[c] : null;
            var data = Conversao.Data(Coluna(mapa.Data));
            decimal? valor = mapa.Valor is not null
                ? Conversao.Valor(Coluna(mapa.Valor))
                : (Conversao.Valor(Coluna(mapa.Credito)) ?? 0) - Math.Abs(Conversao.Valor(Coluna(mapa.Debito)) ?? 0);
            var descricao = Coluna(mapa.Descricao)?.Trim();
            if (data is null || valor is null or 0 || string.IsNullOrWhiteSpace(descricao))
            {
                ignoradas++;
                continue;
            }
            lancamentos.Add(new(data.Value, valor.Value, descricao));
        }

        var avisos = new List<string>();
        if (ignoradas > 0) avisos.Add($"{ignoradas} linha(s) sem data, valor ou descrição foram ignoradas (totais, saldos ou linhas em branco).");

        // Uma coluna só e tudo positivo: o sinal não diz se é entrada ou saída.
        // Com colunas de Entrada/Saída o sinal já vem delas, então nada é invertido.
        if (mapa.Valor is not null && lancamentos.Count > 0 && lancamentos.All(l => l.Valor > 0))
        {
            if (receitas)
                avisos.Add("Todos os valores vieram positivos e a importação foi aberta em Receitas, então ficaram como receitas. Ajuste na revisão se precisar.");
            else
            {
                // Fatura de cartão costuma trazer as compras sem sinal.
                lancamentos = lancamentos.Select(l => l with { Valor = -l.Valor }).ToList();
                avisos.Add("Todos os valores vieram positivos, então considerei todos como despesas (padrão de fatura de cartão). Ajuste na revisão se precisar.");
            }
        }
        return (lancamentos, avisos);
    }

    /// <summary>Cabeçalho e 3 linhas, em texto, para a IA descobrir as colunas.</summary>
    public static string Amostra(List<string[]> linhas) =>
        string.Join('\n', linhas.Take(4).Select((l, i) => $"linha {i}: " + string.Join(" | ", l.Select((c, j) => $"[{j}] {c}"))));

    private static readonly CultureInfo PtBr = new("pt-BR");

    private static string TextoDaCelula(IXLCell celula) => celula.DataType switch
    {
        XLDataType.DateTime => celula.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        // Número de verdade da planilha: vai com vírgula decimal e sem milhar ("12,125"),
        // para o Conversao.Valor não confundir 12.125 com doze mil.
        XLDataType.Number => ((decimal)celula.GetDouble()).ToString("0.############", PtBr),
        _ => celula.GetFormattedString(),
    };

    /// <summary>Divide uma linha de CSV respeitando aspas.</summary>
    private static string[] Dividir(string linha, char separador)
    {
        var campos = new List<string>();
        var atual = new StringBuilder();
        var entreAspas = false;
        for (var i = 0; i < linha.Length; i++)
        {
            var c = linha[i];
            if (c == '"')
            {
                if (entreAspas && i + 1 < linha.Length && linha[i + 1] == '"') { atual.Append('"'); i++; }
                else entreAspas = !entreAspas;
            }
            else if (c == separador && !entreAspas)
            {
                campos.Add(atual.ToString().Trim());
                atual.Clear();
            }
            else atual.Append(c);
        }
        campos.Add(atual.ToString().Trim());
        return campos.ToArray();
    }
}
