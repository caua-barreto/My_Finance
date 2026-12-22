using System.Text;
using System.Text.Json.Nodes;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Chat;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.Ai.Prompts;
using MyFinance.Application.Common;
using MyFinance.Application.Proposals;
using MyFinance.Application.Proposals.Dtos;
using MyFinance.Application.StatementImport;
using MyFinance.Application.StatementImport.Dtos;
using MyFinance.Application.StatementImport.Readers;
using MyFinance.Domain.Transactions;
using MyFinance.Infrastructure.Data;
using MyFinance.Infrastructure.StatementImport;

namespace MyFinance.Tests;

// ---------- apoio ----------

public static class Banco
{
    public static async Task<AppDbContext> CriarAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    public static Transaction Transacao(string descricao, decimal valor, DateTime data, string categoria = "Mercado",
        TransactionType tipo = TransactionType.Expense) => new()
    {
        Description = descricao, Amount = valor, Date = data, Category = categoria, Type = tipo,
        Impressao = Impressao.Calcular(data, valor, descricao),
    };
}

/// <summary>Responde em sequência; cada item é texto ou uma lista de chamadas de ferramenta.</summary>
public class ProvedorRoteirizado(params object[] roteiro) : IProvedorIA
{
    private int _passo;
    public List<IReadOnlyList<MensagemIA>> Recebidas { get; } = [];
    public int ComFerramentas { get; private set; }
    public bool Configurado => true;

    public Task<string> CompletarAsync(IReadOnlyList<MensagemIA> mensagens, bool json, CancellationToken ct)
    {
        Recebidas.Add(mensagens.ToList());
        return Task.FromResult(roteiro[Math.Min(_passo++, roteiro.Length - 1)] as string ?? "texto final");
    }

    public Task<RespostaComFerramentas> CompletarComFerramentasAsync(IReadOnlyList<MensagemIA> mensagens, JsonArray ferramentas, CancellationToken ct)
    {
        Recebidas.Add(mensagens.ToList());
        ComFerramentas++;
        var item = roteiro[Math.Min(_passo++, roteiro.Length - 1)];
        return Task.FromResult(item is ChamadaDeFerramenta[] chamadas
            ? new RespostaComFerramentas("", chamadas)
            : new RespostaComFerramentas((string)item, []));
    }
}

public class OcrFalso(string texto = "", bool disponivel = true) : IOcr
{
    public bool Disponivel => disponivel;
    public Task<string> ImagemParaTextoAsync(byte[] imagem, CancellationToken ct) => Task.FromResult(texto);
    public Task<byte[]> PaginaDoPdfParaImagemAsync(byte[] pdf, int pagina, CancellationToken ct) => Task.FromResult(new byte[] { 1 });
}

public static class Arquivos
{
    public const string Ofx = """
        OFXHEADER:100
        DATA:OFXSGML
        <OFX><BANKMSGSRSV1><STMTTRNRS><STMTRS><BANKTRANLIST>
        <STMTTRN><TRNTYPE>DEBIT<DTPOSTED>20261203120000[-3:BRT]<TRNAMT>-45.90<MEMO>IFOOD *RESTAURANTE
        <STMTTRN><TRNTYPE>CREDIT<DTPOSTED>20261205<TRNAMT>8500.00<MEMO>SALARIO EMPRESA X
        <STMTTRN><TRNTYPE>DEBIT<DTPOSTED>20261210<TRNAMT>-1234.56<NAME>Aluguel dezembro
        </BANKTRANLIST></STMTRS></STMTTRNRS></BANKMSGSRSV1></OFX>
        """;

    public static ServicoDeImportacao Servico(AppDbContext db, IProvedorIA? ia = null, IOcr? ocr = null) => new(
        db,
        new ExtratorPorIA(ia ?? new ProvedorRoteirizado("{}") { }, new MonitorFixo<SystemPromptOpcoes>(Configuracoes.Ler<SystemPromptOpcoes>(SystemPromptOpcoes.Secao))),
        new LeitorDeExcel(),
        new LeitorDePdf(ocr ?? new OcrFalso()),
        ocr ?? new OcrFalso(),
        new RelogioFixo(),
        NullLogger<ServicoDeImportacao>.Instance);
}

// ---------- conversões e leitores ----------

public class ConversaoTests
{
    [Theory]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("-45,90", -45.90)]
    [InlineData("R$ 1.234,56", 1234.56)]
    [InlineData("1234.56", 1234.56)]
    [InlineData("1,234.56", 1234.56)]
    [InlineData("(45,90)", -45.90)]
    [InlineData("45,90 D", -45.90)]
    [InlineData("45,90-", -45.90)]
    [InlineData("1.000", 1000)]
    public void Le_valores_nos_formatos_dos_bancos(string texto, double esperado) =>
        Assert.Equal((decimal)esperado, Conversao.Valor(texto));

    [Theory]
    [InlineData("03/12/2026")]
    [InlineData("3/12/26")]
    [InlineData("2026-12-03")]
    [InlineData("20261203")]
    public void Le_datas_nos_formatos_comuns(string texto) =>
        Assert.Equal(new DateTime(2026, 12, 3), Conversao.Data(texto));

    [Fact]
    public void Texto_em_latin1_vira_texto_correto() =>
        Assert.Equal("Condomínio", Conversao.Texto(Encoding.Latin1.GetBytes("Condomínio")));
}

public class LeitoresTests
{
    [Fact]
    public void Ofx_le_valor_com_sinal_data_e_descricao()
    {
        var r = LeitorOfx.Ler(Encoding.UTF8.GetBytes(Arquivos.Ofx));

        Assert.Equal("ofx", r.Origem);
        Assert.Equal(3, r.Lancamentos.Count);
        Assert.Equal(new LancamentoLido(new DateTime(2026, 12, 3), -45.90m, "IFOOD *RESTAURANTE"), r.Lancamentos[0]);
        Assert.Equal(8500m, r.Lancamentos[1].Valor);
        Assert.Equal("Aluguel dezembro", r.Lancamentos[2].Descricao);
    }

    [Fact]
    public void Arquivo_que_nao_e_ofx_e_recusado() =>
        Assert.Throws<ArquivoInvalidoException>(() => LeitorOfx.Ler(Encoding.UTF8.GetBytes("oi")));

    [Fact]
    public void Csv_com_ponto_e_virgula_e_valores_brasileiros()
    {
        var csv = "Extrato conta corrente\nData;Histórico;Valor\n03/12/2026;IFOOD;-45,90\n05/12/2026;Salário;8.500,00\n;Saldo do dia;1.000,00\n";
        var linhas = LeitorDeTabela.LinhasDoCsv(Encoding.UTF8.GetBytes(csv));
        var (linha, mapa) = LeitorDeTabela.Mapear(linhas)!.Value;
        var (lancamentos, avisos) = LeitorDeTabela.Extrair(linhas, linha, mapa);

        Assert.Equal(1, linha);
        Assert.Equal([-45.90m, 8500m], lancamentos.Select(l => l.Valor));
        Assert.Contains(avisos, a => a.Contains("ignoradas"));
    }

    [Fact]
    public void Csv_com_virgula_aspas_e_colunas_de_entrada_e_saida()
    {
        var csv = "date,description,entrada,saida\n2026-12-03,\"Mercado, Pão de Açúcar\",,120.50\n2026-12-04,Pix recebido,300.00,\n";
        var linhas = LeitorDeTabela.LinhasDoCsv(Encoding.UTF8.GetBytes(csv));
        var (linha, mapa) = LeitorDeTabela.Mapear(linhas)!.Value;
        var (lancamentos, _) = LeitorDeTabela.Extrair(linhas, linha, mapa);

        Assert.Equal("Mercado, Pão de Açúcar", lancamentos[0].Descricao);
        Assert.Equal([-120.50m, 300m], lancamentos.Select(l => l.Valor));
    }

    [Fact]
    public void Fatura_com_tudo_positivo_vira_despesas_com_aviso()
    {
        var linhas = LeitorDeTabela.LinhasDoCsv(Encoding.UTF8.GetBytes("data,title,amount\n2026-12-03,Uber,23.40\n2026-12-04,Netflix,55.90\n"));
        var (linha, mapa) = LeitorDeTabela.Mapear(linhas)!.Value;
        var (lancamentos, avisos) = LeitorDeTabela.Extrair(linhas, linha, mapa);

        Assert.All(lancamentos, l => Assert.True(l.Valor < 0));
        Assert.Contains(avisos, a => a.Contains("fatura"));
    }

    [Fact]
    public void Excel_e_lido_com_datas_e_numeros_reais()
    {
        using var livro = new XLWorkbook();
        var aba = livro.AddWorksheet("Extrato");
        aba.Cell(1, 1).Value = "Data"; aba.Cell(1, 2).Value = "Descrição"; aba.Cell(1, 3).Value = "Valor";
        aba.Cell(2, 1).Value = new DateTime(2026, 12, 3); aba.Cell(2, 2).Value = "Farmácia"; aba.Cell(2, 3).Value = -89.9;
        var memoria = new MemoryStream();
        livro.SaveAs(memoria);

        var linhas = new LeitorDeExcel().LinhasDoExcel(memoria.ToArray());
        var (linha, mapa) = LeitorDeTabela.Mapear(linhas)!.Value;
        var (lancamentos, _) = LeitorDeTabela.Extrair(linhas, linha, mapa);

        Assert.Equal(new LancamentoLido(new DateTime(2026, 12, 3), -89.9m, "Farmácia"), Assert.Single(lancamentos));
    }

    // D3: número com 3 casas decimais não pode virar milhar (1.000× maior).
    [Fact]
    public void Excel_com_tres_casas_decimais_nao_vira_milhar()
    {
        using var livro = new XLWorkbook();
        var aba = livro.AddWorksheet("Extrato");
        aba.Cell(1, 1).Value = "Data"; aba.Cell(1, 2).Value = "Descrição"; aba.Cell(1, 3).Value = "Valor";
        aba.Cell(2, 1).Value = new DateTime(2026, 12, 3); aba.Cell(2, 2).Value = "Gasolina"; aba.Cell(2, 3).Value = -12.125;
        aba.Cell(3, 1).Value = new DateTime(2026, 12, 4); aba.Cell(3, 2).Value = "Aluguel"; aba.Cell(3, 3).Value = -1255;
        var memoria = new MemoryStream();
        livro.SaveAs(memoria);

        var linhas = new LeitorDeExcel().LinhasDoExcel(memoria.ToArray());
        var (linha, mapa) = LeitorDeTabela.Mapear(linhas)!.Value;
        var (lancamentos, _) = LeitorDeTabela.Extrair(linhas, linha, mapa);

        Assert.Equal([-12.125m, -1255m], lancamentos.Select(l => l.Valor));
    }

    [Fact]
    public void Ofx_com_tres_casas_decimais_nao_vira_milhar()
    {
        var ofx = "<OFX><STMTTRN><DTPOSTED>20261203<TRNAMT>-45.500<MEMO>Posto\n<STMTTRN><DTPOSTED>20261204<TRNAMT>-1.234,56<MEMO>Formato brasileiro\n</BANKTRANLIST></OFX>";
        var r = LeitorOfx.Ler(Encoding.UTF8.GetBytes(ofx));
        Assert.Equal([-45.5m, -1234.56m], r.Lancamentos.Select(l => l.Valor));
    }

    [Fact]
    public void Csv_com_ponto_de_milhar_continua_milhar() =>
        Assert.Equal(1000m, Conversao.Valor("1.000"));

    // D4: a regra de "fatura de cartão" não pode inverter receitas.
    [Fact]
    public void Colunas_de_entrada_e_saida_nunca_sao_invertidas()
    {
        var linhas = LeitorDeTabela.LinhasDoCsv(Encoding.UTF8.GetBytes("Data;Histórico;Entrada;Saída\n05/12/2026;Salário;8500,00;\n20/12/2026;Freela;1200,00;\n"));
        var (linha, mapa) = LeitorDeTabela.Mapear(linhas)!.Value;
        var (lancamentos, avisos) = LeitorDeTabela.Extrair(linhas, linha, mapa);

        Assert.All(lancamentos, l => Assert.True(l.Valor > 0));
        Assert.DoesNotContain(avisos, a => a.Contains("despesas"));
    }

    [Fact]
    public void Tudo_positivo_importado_em_receitas_continua_receita()
    {
        var linhas = LeitorDeTabela.LinhasDoCsv(Encoding.UTF8.GetBytes("Data;Descrição;Valor\n05/12/2026;Salário;8500,00\n10/12/2026;Dividendos;120,00\n"));
        var (linha, mapa) = LeitorDeTabela.Mapear(linhas)!.Value;

        var (receitas, avisoReceitas) = LeitorDeTabela.Extrair(linhas, linha, mapa, receitas: true);
        var (despesas, avisoDespesas) = LeitorDeTabela.Extrair(linhas, linha, mapa);

        Assert.All(receitas, l => Assert.True(l.Valor > 0));
        Assert.Contains(avisoReceitas, a => a.Contains("receitas"));
        Assert.All(despesas, l => Assert.True(l.Valor < 0));
        Assert.Contains(avisoDespesas, a => a.Contains("despesas"));
    }

    [Fact]
    public void Resposta_da_ia_e_conferida_item_a_item()
    {
        var lidos = ExtratorPorIA.Ler("""
            {"lancamentos":[
              {"data":"2026-12-03","descricao":"IFOOD","valor":-45.9,"categoria":"Alimentação fora"},
              {"data":"ontem","descricao":"sem data","valor":-10},
              {"data":"2026-12-04","descricao":"","valor":-10},
              {"data":"2026-12-05","descricao":"zero","valor":0},
              {"data":"2026-12-06","descricao":"texto","valor":"-1.234,56"}
            ]}
            """);

        Assert.Equal(["IFOOD", "texto"], lidos.Select(l => l.Descricao));
        Assert.Equal(-1234.56m, lidos[1].Valor);
        Assert.Empty(ExtratorPorIA.Ler("não é json"));
    }

    [Fact]
    public void Categorizador_usa_historico_depois_regras()
    {
        var c = new Categorizador([("IFOOD *Restaurante", "Delivery")]);

        Assert.Equal("Delivery", c.Categorizar("ifood restaurante", -10));
        Assert.Equal("Alimentação fora", c.Categorizar("IFOOD *OUTRO", -10));
        Assert.Equal("Transporte", c.Categorizar("UBER *TRIP", -10));
        Assert.Equal("Outros", c.Categorizar("Loja qualquer", -10));
        Assert.Equal("Outras receitas", c.Categorizar("Loja qualquer", 10));
    }
}

// ---------- importação e aplicação ----------

public class ImportacaoTests
{
    [Fact]
    public async Task Importar_nao_grava_e_reimportar_marca_duplicados()
    {
        await using var db = await Banco.CriarAsync();
        var servico = Arquivos.Servico(db);

        var primeira = await servico.ImportarAsync("extrato.ofx", Encoding.UTF8.GetBytes(Arquivos.Ofx), default);
        Assert.Equal(3, primeira.Propostas.Count);
        Assert.Empty(await db.Transactions.ToListAsync());               // nada gravado
        Assert.All(primeira.Propostas, p => Assert.False(p.Duplicada));
        Assert.Equal(TransactionType.Income, primeira.Propostas[1].Transacao!.Tipo);
        Assert.Equal("Alimentação fora", primeira.Propostas[0].Transacao!.Categoria);

        var aplicador = new AplicadorDePropostas(db, new RelogioFixo());
        Assert.Empty(await aplicador.ValidarAsync(primeira.Propostas, default));
        await aplicador.AplicarAsync(primeira.Propostas, default);
        Assert.All(await db.Transactions.ToListAsync(), t => Assert.Equal("importacao", t.Origem));

        var segunda = await servico.ImportarAsync("extrato.ofx", Encoding.UTF8.GetBytes(Arquivos.Ofx), default);
        Assert.All(segunda.Propostas, p => Assert.True(p.Duplicada));
        Assert.Contains(segunda.Avisos, a => a.Contains("já parecem existir"));
    }

    [Fact]
    public async Task Mesmo_valor_com_um_dia_de_diferenca_conta_como_duplicado()
    {
        await using var db = await Banco.CriarAsync();
        db.Transactions.Add(Banco.Transacao("iFood", 45.90m, new DateTime(2026, 12, 4)));
        await db.SaveChangesAsync();

        var r = await Arquivos.Servico(db).ImportarAsync("extrato.ofx", Encoding.UTF8.GetBytes(Arquivos.Ofx), default);

        Assert.True(r.Propostas.Single(p => p.Transacao!.Valor == 45.90m).Duplicada);
        Assert.False(r.Propostas.Single(p => p.Transacao!.Valor == 8500m).Duplicada);
    }

    [Fact]
    public async Task Datas_futuras_sao_ignoradas_com_aviso()
    {
        await using var db = await Banco.CriarAsync();
        var csv = "Data;Descrição;Valor\n03/12/2026;Mercado;-100,00\n03/01/2027;Parcela 2/3;-50,00\n";

        var r = await Arquivos.Servico(db).ImportarAsync("extrato.csv", Encoding.UTF8.GetBytes(csv), default);

        Assert.Single(r.Propostas);
        Assert.Contains(r.Avisos, a => a.Contains("data futura"));
    }

    [Fact]
    public async Task Importar_pela_aba_receitas_mantem_receitas()
    {
        await using var db = await Banco.CriarAsync();
        var csv = "Data;Descrição;Valor\n05/12/2026;Salário;8500,00\n";

        var r = await Arquivos.Servico(db).ImportarAsync("receitas.csv", Encoding.UTF8.GetBytes(csv), default, aba: "receita");

        Assert.Equal(TransactionType.Income, Assert.Single(r.Propostas).Transacao!.Tipo);
    }

    [Fact]
    public async Task Formato_desconhecido_e_pdf_sem_chave_tem_mensagem_clara()
    {
        await using var db = await Banco.CriarAsync();
        var semChave = new ExtratorSemChave();

        var formato = await Assert.ThrowsAsync<ArquivoInvalidoException>(() =>
            Arquivos.Servico(db).ImportarAsync("foto.gif", [1, 2, 3], default));
        var pdf = await Assert.ThrowsAsync<ArquivoInvalidoException>(() =>
            Arquivos.Servico(db, semChave).ImportarAsync("fatura.pdf", [1, 2, 3], default));

        Assert.Contains("Formato não suportado", formato.Message);
        Assert.Contains("DeepSeek", pdf.Message);
    }

    [Fact]
    public async Task Pdf_com_texto_vai_para_a_ia_e_volta_como_propostas()
    {
        await using var db = await Banco.CriarAsync();
        var construtor = new UglyToad.PdfPig.Writer.PdfDocumentBuilder();
        var pagina = construtor.AddPage(UglyToad.PdfPig.Content.PageSize.A4);
        var fonte = construtor.AddStandard14Font(UglyToad.PdfPig.Fonts.Standard14Fonts.Standard14Font.Helvetica);
        pagina.AddText("03/12 IFOOD RESTAURANTE 45,90 - 04/12 UBER TRIP 23,40", 10, new UglyToad.PdfPig.Core.PdfPoint(40, 700), fonte);
        var ia = new ProvedorRoteirizado("""{"lancamentos":[{"data":"2026-12-03","descricao":"IFOOD","valor":-45.9,"categoria":"Alimentação fora"},{"data":"2026-12-04","descricao":"UBER","valor":-23.4}]}""");

        var r = await Arquivos.Servico(db, ia).ImportarAsync("fatura.pdf", construtor.Build(), default);

        Assert.Equal("pdf-texto", r.Origem);
        Assert.Equal(2, r.Propostas.Count);
        Assert.Equal("Transporte", r.Propostas[1].Transacao!.Categoria);   // sem categoria da IA: regra local
        var enviado = ia.Recebidas.Single()[1].Conteudo;
        Assert.Contains("<<<ARQUIVO>>>", enviado);
        Assert.Contains("IFOOD RESTAURANTE", enviado);
    }

    [Fact]
    public async Task Imagem_usa_ocr_local_e_so_o_texto_vai_para_a_ia()
    {
        await using var db = await Banco.CriarAsync();
        var ia = new ProvedorRoteirizado("""{"lancamentos":[{"data":"2026-12-03","descricao":"Padaria","valor":-12}]}""");

        var r = await Arquivos.Servico(db, ia, new OcrFalso("03/12 Padaria 12,00")).ImportarAsync("print.png", [0x89, 0x50], default);

        Assert.Equal("ocr", r.Origem);
        Assert.Single(r.Propostas);
        Assert.Contains("03/12 Padaria 12,00", ia.Recebidas.Single()[1].Conteudo);
    }

    private class ExtratorSemChave : IProvedorIA
    {
        public bool Configurado => false;
        public Task<string> CompletarAsync(IReadOnlyList<MensagemIA> mensagens, bool json, CancellationToken ct) => throw new InvalidOperationException();
    }
}

public class AplicadorTests
{
    [Fact]
    public async Task Lote_com_um_erro_nao_grava_nada()
    {
        await using var db = await Banco.CriarAsync();
        var aplicador = new AplicadorDePropostas(db, new RelogioFixo());
        List<Proposta> lote =
        [
            new(Acoes.Criar, Entidades.Transacao, null, new("Mercado", 100, new DateTime(2026, 12, 1), TransactionType.Expense, "Mercado"), null, null),
            new(Acoes.Criar, Entidades.Transacao, null, new("Futuro", 100, new DateTime(2027, 1, 1), TransactionType.Expense, "Mercado"), null, null),
            new(Acoes.Excluir, Entidades.Transacao, 999, null, null, null),
        ];

        var erros = await aplicador.ValidarAsync(lote, default);

        Assert.Equal([1, 2], erros.Select(e => e.Indice));
        Assert.Empty(await db.Transactions.ToListAsync());
    }

    [Fact]
    public async Task Alterar_muda_so_os_campos_enviados_e_recalcula_a_impressao()
    {
        await using var db = await Banco.CriarAsync();
        var t = Banco.Transacao("iFood", 45, new DateTime(2026, 12, 3), "Alimentação fora");
        db.Transactions.Add(t);
        await db.SaveChangesAsync();
        var aplicador = new AplicadorDePropostas(db, new RelogioFixo());
        List<Proposta> lote = [new(Acoes.Alterar, Entidades.Transacao, t.Id, new(null, 54, null, null, null), null, null)];

        Assert.Empty(await aplicador.ValidarAsync(lote, default));
        await aplicador.AplicarAsync(lote, default);

        var salvo = await db.Transactions.AsNoTracking().SingleAsync();
        Assert.Equal((54m, "iFood", "Alimentação fora"), (salvo.Amount, salvo.Description, salvo.Category));
        Assert.Equal(Impressao.Calcular(salvo.Date, 54, "iFood"), salvo.Impressao);
    }
}

// ---------- agente do chat ----------

public class AgenteDoChatTests
{
    private static AgenteDoChat Criar(AppDbContext db, IProvedorIA provedor)
    {
        var prompts = new MonitorFixo<SystemPromptOpcoes>(Configuracoes.Ler<SystemPromptOpcoes>(SystemPromptOpcoes.Secao));
        return new AgenteDoChat(new ExecutorDeFerramentas(db), provedor, new Especialistas(prompts), prompts,
            new MonitorFixo<ConversaOpcoes>(Configuracoes.Ler<ConversaOpcoes>(ConversaOpcoes.Secao)),
            new RelogioFixo(), NullLogger<AgenteDoChat>.Instance);
    }

    private static ChamadaDeFerramenta[] Chamar(params (string Nome, string Args)[] chamadas) =>
        chamadas.Select((c, i) => new ChamadaDeFerramenta($"c{i}", c.Nome, c.Args)).ToArray();

    [Fact]
    public async Task Conversa_leva_o_historico_e_a_pergunta()
    {
        await using var db = await Banco.CriarAsync();
        var provedor = new ProvedorRoteirizado(" resposta ");

        var r = await Criar(db, provedor).ConversarAsync("despesas", new("dez/26"),
            [new Mensagem("voce", "Oi", null), new Mensagem("ia", "Olá!", null)], " Onde cortar? ", default);

        Assert.Equal("resposta", r.Texto);
        var enviadas = provedor.Recebidas.Single();
        Assert.Equal(["system", "user", "assistant", "user", "assistant", "user"], enviadas.Select(m => m.Papel));
        Assert.Equal("Onde cortar?", enviadas[^1].Conteudo);
    }

    [Fact]
    public async Task Resposta_do_chat_sai_sem_travessao_e_sem_negrito_solto()
    {
        await using var db = await Banco.CriarAsync();
        var r = await Criar(db, new ProvedorRoteirizado("Você gastou **R$ 50 — mais que o normal."))
            .ConversarAsync("despesas", new("dez/26"), [], "Quanto gastei?", default);

        Assert.Equal("Você gastou R$ 50, mais que o normal.", r.Texto);
    }

    [Fact]
    public async Task Busca_no_banco_propoe_e_nao_grava_nada()
    {
        await using var db = await Banco.CriarAsync();
        var ifood = Banco.Transacao("IFOOD *Restaurante", 45, new DateTime(2026, 12, 18), "Alimentação fora");
        db.Transactions.Add(ifood);
        await db.SaveChangesAsync();
        var provedor = new ProvedorRoteirizado(
            Chamar(("buscar_transacoes", """{"texto":"ifood"}""")),
            Chamar(("propor_correcao", $$"""{"entidade":"transacao","id":{{ifood.Id}},"valor":54}"""),
                   ("propor_lancamento", """{"descricao":"Padaria","valor":12,"data":"2026-12-19","tipo":"despesa","categoria":"Alimentação fora"}""")),
            "Preparei a correção e o novo lançamento.");

        var r = await Criar(db, provedor).ConversarAsync("despesas", new("dez/26"), [], "o ifood foi 54 e gastei 12 na padaria hoje", default);

        Assert.Equal(2, r.Propostas.Count);
        Assert.Equal((Acoes.Alterar, ifood.Id, 54m), (r.Propostas[0].Acao, r.Propostas[0].Id!.Value, r.Propostas[0].Transacao!.Valor!.Value));
        Assert.Contains("Hoje: IFOOD *Restaurante", r.Propostas[0].Motivo);
        Assert.Equal("chat", r.Propostas[1].Origem);
        Assert.Equal(45m, (await db.Transactions.AsNoTracking().SingleAsync()).Amount);   // banco intacto

        var resultadoDaBusca = provedor.Recebidas[1].Last();
        Assert.Equal(("tool", "c0"), (resultadoDaBusca.Papel, resultadoDaBusca.IdDaChamada));
        Assert.Contains("IFOOD *Restaurante", resultadoDaBusca.Conteudo);
    }

    [Fact]
    public async Task Erros_voltam_ao_modelo_sem_criar_proposta()
    {
        await using var db = await Banco.CriarAsync();
        var provedor = new ProvedorRoteirizado(
            Chamar(("propor_lancamento", """{"descricao":"Algo","valor":10}"""),
                   ("propor_exclusao", """{"entidade":"transacao","id":999}"""),
                   ("propor_lancamento", """{"descricao":"Viagem","valor":10,"data":"2027-01-10","tipo":"despesa","categoria":"Viagem"}"""),
                   ("apagar_tudo", "{}")),
            "Qual foi a data e a categoria?");

        var r = await Criar(db, provedor).ConversarAsync("despesas", new("dez/26"), [], "gastei 10", default);

        Assert.Empty(r.Propostas);
        var erros = provedor.Recebidas[1].Where(m => m.Papel == "tool").Select(m => m.Conteudo).ToList();
        Assert.Equal(4, erros.Count);
        Assert.All(erros, e => Assert.Contains("erro", e));
    }

    [Fact]
    public async Task Para_depois_de_quatro_rodadas_e_responde_em_texto()
    {
        await using var db = await Banco.CriarAsync();
        var semFim = Chamar(("listar_investimentos", "{}"));
        var provedor = new ProvedorRoteirizado(semFim, semFim, semFim, "Resposta final");

        var r = await Criar(db, provedor).ConversarAsync("investimentos", new("dez/26"), [], "lista", default);

        Assert.Equal("Resposta final", r.Texto);
        Assert.Equal(AgenteDoChat.MaximoDeRodadas - 1, provedor.ComFerramentas);
        Assert.DoesNotContain(provedor.Recebidas.Last(), m => m.Papel == "tool" || m.Chamadas is not null);
    }
}
