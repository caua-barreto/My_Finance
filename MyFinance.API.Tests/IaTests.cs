using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using MyFinance.API.Ia;
using MyFinance.API.Ia.Fatos;
using MyFinance.API.Ia.Provedores;

namespace MyFinance.API.Tests;

public class CalculadoraDeFatosTests
{
    private static ResumoTransacoes Despesas(decimal total, PeriodoAnterior? anterior, params TotalCategoria[] categorias) =>
        new(total, categorias.Length, [.. categorias], anterior);

    [Fact]
    public void Formata_valores_em_reais_e_percentuais_pt_br()
    {
        Assert.Equal("R$ 1.234,50", CalculadoraDeFatos.Reais(1234.5m));
        Assert.Equal("-R$ 10,00", CalculadoraDeFatos.Reais(-10m));
        Assert.Equal("+18,5%", CalculadoraDeFatos.Pct(18.5m, comSinal: true));
        Assert.Equal("-4%", CalculadoraDeFatos.Pct(-4m, comSinal: true));
    }

    [Fact]
    public void Mostra_variacao_por_categoria_e_categoria_nova()
    {
        var ctx = new ContextoFinanceiro("nov/26", Despesas: Despesas(1200, new PeriodoAnterior(1000, [new("Lazer", 400, 100)]),
            new("Lazer", 500, 41.7m), new("Pets", 700, 58.3m)));

        var folha = CalculadoraDeFatos.Montar(ctx);

        Assert.Contains("Variação contra o período anterior: +20%", folha);
        Assert.Contains("Lazer: R$ 500,00 (41,7% do total); antes R$ 400,00, variação +25%", folha);
        Assert.Contains("Pets: R$ 700,00 (58,3% do total); categoria NOVA", folha);
    }

    [Fact]
    public void Mes_em_andamento_usa_comparacao_proporcional_e_projecao()
    {
        var ctx = new ContextoFinanceiro("dez/26", new MesEmAndamento(15, 30),
            Despesas: Despesas(600, new PeriodoAnterior(1000, []), new TotalCategoria("Mercado", 600, 100)));

        var folha = CalculadoraDeFatos.Montar(ctx);

        Assert.Contains("dia 15 de 30", folha);
        Assert.Contains("Mês anterior até o mesmo dia (proporcional): R$ 500,00", folha);
        Assert.Contains("Ritmo contra o mês anterior, na mesma altura: +20%", folha);
        Assert.Contains("(ESTIMATIVA): R$ 1.200,00", folha);
        Assert.DoesNotContain("Variação contra o período anterior", folha);
    }

    [Fact]
    public void Metas_mostram_aporte_necessario_e_se_a_sobra_cobre()
    {
        var ctx = new ContextoFinanceiro("dez/26", SobraMediaMensal: 1000,
            Metas: [new MetaNoContexto("Viagem", 6000, 1200, "2027-12", 12)]);

        var folha = CalculadoraDeFatos.Montar(ctx);

        Assert.Contains("precisa de R$ 400,00 por mês", folha);
        Assert.Contains("COBRE os aportes, com folga de R$ 600,00", folha);
    }
}

public class ValidadorDeAnaliseTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 19);

    private static Analise Validar(string json, params string[] metas) =>
        ValidadorDeAnalise.Validar(json, metas, Hoje, new DateTime(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc));

    [Fact]
    public void Aceita_json_bom_e_limpa_tons_invalidos()
    {
        var a = Validar("""
            { "topicos": ["Um.", "  ", "Dois."],
              "insights": [{ "tom": "Alerta", "titulo": "T", "texto": "X" }, { "tom": "bravo", "titulo": "T", "texto": "X" }],
              "sugestoesDeMetas": [] }
            """);

        Assert.Equal(["Um.", "Dois."], a.Topicos);
        Assert.Single(a.Insights);
        Assert.Equal("alerta", a.Insights[0].Tom);
    }

    [Fact]
    public void Recusa_json_invalido_ou_sem_topicos()
    {
        Assert.Throws<FormatoInvalidoException>(() => Validar("isto não é json"));
        Assert.Throws<FormatoInvalidoException>(() => Validar("""{ "topicos": [] }"""));
    }

    [Fact]
    public void Descarta_sugestoes_repetidas_no_passado_ou_sem_valor()
    {
        var a = Validar("""
            { "topicos": ["Ok."],
              "sugestoesDeMetas": [
                { "nome": "Reserva de Emergência", "alvo": 20000, "prazo": "2027-12", "motivo": "m" },
                { "nome": "Viagem", "alvo": 5000, "prazo": "2026-11", "motivo": "m" },
                { "nome": "Carro", "alvo": 0, "prazo": "2028-01", "motivo": "m" },
                { "nome": "Curso", "alvo": 3000, "prazo": "2027-13", "motivo": "m" },
                { "nome": "Notebook novo", "alvo": 7000, "prazo": "2027-06", "motivo": "m" }
              ] }
            """, "reserva de emergencia");

        var s = Assert.Single(a.SugestoesDeMetas);
        Assert.Equal("Notebook novo", s.Nome);
    }
}

public class AnalistaIATests
{
    private class ProvedorFalso(params string[] respostas) : IProvedorIA
    {
        private int _i;
        public int Chamadas => _i;
        public bool Configurado => true;
        public Task<string> CompletarAsync(IReadOnlyList<MensagemIA> mensagens, bool json, CancellationToken ct)
        {
            var i = Interlocked.Increment(ref _i) - 1;
            return Task.FromResult(respostas[Math.Min(i, respostas.Length - 1)]);
        }
    }

    private static AnalistaIA Criar(IProvedorIA provedor) => Configuracoes.CriarAnalista(provedor);

    private static readonly ContextoFinanceiro Ctx = new("dez/26", Despesas: new(100, 1, [new("Lazer", 100, 100)], null));

    [Fact]
    public async Task Mesmo_contexto_usa_o_cache()
    {
        var provedor = new ProvedorFalso("""{ "topicos": ["Texto."] }""");
        var analista = Criar(provedor);

        await analista.AnalisarAsync("despesas", Ctx, CancellationToken.None);
        var segunda = await analista.AnalisarAsync("despesas", Ctx, CancellationToken.None);

        Assert.Equal(1, provedor.Chamadas);
        Assert.Equal("Texto.", segunda.Topicos[0]);
    }

    [Fact]
    public async Task Tenta_de_novo_uma_vez_quando_o_json_vem_quebrado()
    {
        var provedor = new ProvedorFalso("quebrado", """{ "topicos": ["Certo."] }""");

        var analise = await Criar(provedor).AnalisarAsync("despesas", Ctx, CancellationToken.None);

        Assert.Equal(2, provedor.Chamadas);
        Assert.Equal("Certo.", analise.Topicos[0]);
    }

    [Fact]
    public async Task Conversa_leva_o_historico_e_a_pergunta()
    {
        IReadOnlyList<MensagemIA>? enviadas = null;
        var provedor = new ProvedorCaptura(m => enviadas = m);

        var texto = await Criar(provedor).ConversarAsync("despesas", Ctx,
            [new Mensagem("voce", "Oi", null), new Mensagem("ia", "Olá!", null)], " Onde cortar? ", CancellationToken.None);

        Assert.Equal("resposta", texto);
        Assert.Equal(["system", "user", "assistant", "user", "assistant", "user"], enviadas!.Select(m => m.Papel));
        Assert.Equal("Onde cortar?", enviadas![^1].Conteudo);
    }

    [Fact]
    public async Task Resposta_do_chat_sai_sem_travessao_e_sem_negrito_solto()
    {
        var texto = await Criar(new ProvedorFalso("Você gastou **R$ 50 — mais que o normal.")).ConversarAsync(
            "despesas", Ctx, [], "Quanto gastei?", CancellationToken.None);

        Assert.Equal("Você gastou R$ 50, mais que o normal.", texto);
    }

    private class ProvedorCaptura(Action<IReadOnlyList<MensagemIA>> capturar) : IProvedorIA
    {
        public bool Configurado => true;
        public Task<string> CompletarAsync(IReadOnlyList<MensagemIA> mensagens, bool json, CancellationToken ct)
        {
            capturar(mensagens);
            return Task.FromResult(" resposta ");
        }
    }
}

public class LimparTextoTests
{
    [Theory]
    [InlineData("R$ 10,00 — uma estimativa, não um valor fechado.", "R$ 10,00, uma estimativa, não um valor fechado.")]
    [InlineData("Aluguel – o maior peso – segue igual.", "Aluguel, o maior peso, segue igual.")]
    [InlineData("**Ritmo:** 19,5% acima.", "**Ritmo:** 19,5% acima.")]
    [InlineData("**Ritmo: 19,5% acima.", "Ritmo: 19,5% acima.")]
    [InlineData("Valor  com   espaços .", "Valor com espaços.")]
    [InlineData("— Mercado\n— Lazer", "- Mercado\n- Lazer")]
    public void Ajusta_travessao_negrito_solto_e_espacos(string entrada, string esperado) =>
        Assert.Equal(esperado, ValidadorDeAnalise.LimparTexto(entrada));

    [Fact]
    public void Validador_limpa_os_topicos_e_respeita_o_maximo()
    {
        var json = """
            { "topicos": ["**A:** um — dois", "**B:** b", "**C:** c", "**D:** d", "**E:** e", "**F:** f"],
              "insights": [{ "tom": "dica", "titulo": "**T", "texto": "x — y" }] }
            """;

        var a = ValidadorDeAnalise.Validar(json, [], new DateOnly(2026, 12, 19), DateTime.UtcNow, new AnaliseOpcoes { MaxTopicos = 5 });

        Assert.Equal(5, a.Topicos.Count);
        Assert.Equal("**A:** um, dois", a.Topicos[0]);
        Assert.Equal("T", a.Insights[0].Titulo);
        Assert.Equal("x, y", a.Insights[0].Texto);
    }

    [Fact]
    public void System_prompt_real_pede_topicos_e_proibe_travessao()
    {
        var p = Configuracoes.Ler<SystemPromptOpcoes>(SystemPromptOpcoes.Secao);

        Assert.Contains("\"topicos\"", SystemPromptOpcoes.Juntar(p.FormatoAnalise));
        Assert.DoesNotContain("paragrafos", SystemPromptOpcoes.Juntar(p.FormatoAnalise));
        Assert.Contains("travessão", SystemPromptOpcoes.Juntar(p.Regras));
    }
}
