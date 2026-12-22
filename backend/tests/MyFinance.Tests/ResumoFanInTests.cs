using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Options;

namespace MyFinance.Tests;

/// <summary>Provedor falso que responde conforme a seção do prompt de sistema e registra cada chamada.</summary>
public class ProvedorPorSecao(Func<string, string?> responder) : IProvedorIA
{
    private static readonly (string Marca, string Secao)[] Marcas =
    [
        ("SEÇÃO: Resumo", "resumo"), ("SEÇÃO: Receitas", "receitas"), ("SEÇÃO: Despesas", "despesas"),
        ("SEÇÃO: Metas", "metas"), ("SEÇÃO: Investimentos", "investimentos"),
    ];

    public ConcurrentQueue<(string Secao, IReadOnlyList<MensagemIA> Mensagens)> Chamadas { get; } = new();
    public bool Configurado => true;

    public int Quantas(string secao) => Chamadas.Count(c => c.Secao == secao);

    public Task<string> CompletarAsync(IReadOnlyList<MensagemIA> mensagens, bool json, CancellationToken ct)
    {
        var secao = Marcas.First(m => mensagens[0].Conteudo.Contains(m.Marca)).Secao;
        Chamadas.Enqueue((secao, mensagens));
        var resposta = responder(secao);
        return resposta is null
            ? Task.FromException<string>(new FalhaDoProvedorException("fora do ar"))
            : Task.FromResult(resposta);
    }

    /// <summary>Resposta padrão: cada área devolve um destaque com o próprio nome.</summary>
    public static string? Padrao(string secao) => secao == "resumo"
        ? """{ "topicos": ["Resumo final."], "insights": [{ "tom": "dica", "titulo": "T", "texto": "X" }] }"""
        : $$"""{ "topicos": ["Texto de {{secao}}."], "paraOResumo": ["Destaque de {{secao}}"] }""";
}

public class DivisorDeContextoTests
{
    private static readonly ResumoTransacoes Mes = new(100, 2, [new("Lazer", 100, 100)], new PeriodoAnterior(80, []));
    private static readonly CarteiraNoContexto Carteira = new(1000, 900, 11.1m, [new("Ações", 1000, 100)], []);
    private static readonly IndicadoresNoContexto Indicadores = new(5.4m, 14.25m, 4.7m, 3.9m);
    private static readonly List<MetaNoContexto> Metas = [new("Viagem", 6000, 1200, "2027-12", 12)];

    private static ContextoFinanceiro ContextoDoResumo() => new(
        "dez/26", new MesEmAndamento(19, 31), Mes, Mes, 500, 3000, Metas, "Moro sozinho.", Carteira, Indicadores);

    private static string Json(ContextoFinanceiro c) => JsonSerializer.Serialize(c);

    [Fact]
    public void Separa_em_quatro_areas_no_mesmo_formato_que_as_abas_enviam()
    {
        var areas = DivisorDeContexto.Dividir(ContextoDoResumo());

        // O que cada aba do frontend manda (painel-transacoes.ts, metas.ts, investimentos.ts).
        Assert.Equal(Json(new("dez/26", new MesEmAndamento(19, 31), Despesas: Mes)), Json(areas["despesas"]));
        Assert.Equal(Json(new("dez/26", new MesEmAndamento(19, 31), Receitas: Mes)), Json(areas["receitas"]));
        Assert.Equal(Json(new("os últimos 3 meses", SobraMediaMensal: 500, DespesaMediaMensal: 3000, Metas: Metas, Perfil: "Moro sozinho.")),
            Json(areas["metas"]));
        Assert.Equal(Json(new("a carteira atual", Carteira: Carteira, Indicadores: Indicadores)), Json(areas["investimentos"]));
    }

    [Fact]
    public void Area_sem_dados_nao_e_gerada()
    {
        var areas = DivisorDeContexto.Dividir(new ContextoFinanceiro("dez/26", Despesas: Mes));

        Assert.Equal(["despesas"], areas.Keys);
    }
}

public class ResumoFanInTests
{
    private static readonly ResumoTransacoes Mes = new(100, 2, [new("Lazer", 100, 100)], null);

    private static readonly ContextoFinanceiro Resumo = new(
        "dez/26", Receitas: Mes, Despesas: Mes, SobraMediaMensal: 500, DespesaMediaMensal: 3000,
        Metas: [new("Viagem", 6000, 1200, "2027-12", 12)], Perfil: "",
        Carteira: new(1000, 900, 11.1m, [new("Ações", 1000, 100)], []));

    private static AnalistaIA Criar(IProvedorIA provedor, IMemoryCache cache, bool usarEspecialistas = true)
    {
        var analista = Configuracoes.CriarAnalista(provedor, cache: cache, analise: o => o.ResumoUsaEspecialistas = usarEspecialistas);
        return analista;
    }

    [Fact]
    public async Task Resumo_frio_gera_as_quatro_areas_e_recebe_os_destaques()
    {
        var provedor = new ProvedorPorSecao(ProvedorPorSecao.Padrao);

        var analise = await Criar(provedor, new MemoryCache(new MemoryCacheOptions()))
            .AnalisarAsync("resumo", Resumo, CancellationToken.None);

        Assert.Equal("Resumo final.", analise.Topicos[0]);
        Assert.Equal(5, provedor.Chamadas.Count);
        foreach (var area in new[] { "receitas", "despesas", "metas", "investimentos", "resumo" })
            Assert.Equal(1, provedor.Quantas(area));

        var mensagemDoResumo = provedor.Chamadas.Single(c => c.Secao == "resumo").Mensagens[^1].Conteudo;
        Assert.Contains("ANÁLISES DAS OUTRAS ÁREAS", mensagemDoResumo);
        Assert.Contains("- Destaque de despesas", mensagemDoResumo);
        Assert.Contains("- Destaque de investimentos", mensagemDoResumo);
        Assert.Empty(analise.ParaOResumo!); // o próprio Resumo não entrega destaques
    }

    [Fact]
    public async Task Com_as_abas_no_cache_o_resumo_faz_uma_chamada_so()
    {
        var provedor = new ProvedorPorSecao(ProvedorPorSecao.Padrao);
        var cache = new MemoryCache(new MemoryCacheOptions());
        var analista = Criar(provedor, cache);

        // O usuário já abriu as 4 abas, que mandam exatamente estes contextos.
        foreach (var (secao, ctx) in DivisorDeContexto.Dividir(Resumo))
            await analista.AnalisarAsync(secao, ctx, CancellationToken.None);
        var antes = provedor.Chamadas.Count;

        await analista.AnalisarAsync("resumo", Resumo, CancellationToken.None);

        Assert.Equal(4, antes);
        Assert.Equal(5, provedor.Chamadas.Count);
    }

    [Fact]
    public async Task Area_que_falha_vira_indisponivel_e_o_resumo_nao_fica_no_cache()
    {
        var investimentosFora = true;
        var provedor = new ProvedorPorSecao(s => s == "investimentos" && investimentosFora ? null : ProvedorPorSecao.Padrao(s));
        var analista = Criar(provedor, new MemoryCache(new MemoryCacheOptions()));

        var parcial = await analista.AnalisarAsync("resumo", Resumo, CancellationToken.None);

        Assert.Equal("Resumo final.", parcial.Topicos[0]);
        var mensagem = provedor.Chamadas.Single(c => c.Secao == "resumo").Mensagens[^1].Conteudo;
        Assert.Contains("Investimentos: análise indisponível agora.", mensagem);

        // Próxima visita: só a área que falhou é gerada de novo, e o Resumo é refeito.
        investimentosFora = false;
        await analista.AnalisarAsync("resumo", Resumo, CancellationToken.None);

        Assert.Equal(1, provedor.Quantas("despesas"));
        Assert.Equal(2, provedor.Quantas("investimentos"));
        Assert.Equal(2, provedor.Quantas("resumo"));

        // Agora completo, o Resumo vai para o cache.
        await analista.AnalisarAsync("resumo", Resumo, CancellationToken.None);
        Assert.Equal(2, provedor.Quantas("resumo"));
    }

    [Fact]
    public async Task Desligado_no_configs_o_resumo_faz_uma_chamada_sem_as_areas()
    {
        var provedor = new ProvedorPorSecao(ProvedorPorSecao.Padrao);

        await Criar(provedor, new MemoryCache(new MemoryCacheOptions()), usarEspecialistas: false)
            .AnalisarAsync("resumo", Resumo, CancellationToken.None);

        var (secao, mensagens) = Assert.Single(provedor.Chamadas);
        Assert.Equal("resumo", secao);
        Assert.DoesNotContain("ANÁLISES DAS OUTRAS ÁREAS", mensagens[^1].Conteudo);
    }

    [Fact]
    public void System_prompt_real_pede_paraOResumo()
    {
        var p = Configuracoes.Ler<SystemPromptOpcoes>(SystemPromptOpcoes.Secao);

        Assert.Contains("paraOResumo", SystemPromptOpcoes.Juntar(p.FormatoAnalise));
        Assert.False(string.IsNullOrWhiteSpace(p.CabecalhoDasAreas));
    }
}
