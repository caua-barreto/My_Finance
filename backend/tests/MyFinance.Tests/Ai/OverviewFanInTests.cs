// =====================================================================
// OVERVIEW FAN IN TESTS (o Resumo a partir das 4 áreas)
// =====================================================================

using Microsoft.Extensions.Caching.Memory;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Options;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.Ai;

public class OverviewFanInTests
{
    private static readonly TransactionSummary Month = new(100, 2, [new("Lazer", 100, 100)], null);

    private static readonly FinancialContext OverviewContext = new(
        "dez/26", Income: Month, Expenses: Month, AverageMonthlySurplus: 500, AverageMonthlyExpenses: 3000,
        Goals: [new("Viagem", 6000, 1200, "2027-12", 12)], Profile: "",
        Portfolio: new(1000, 900, 11.1m, [new("Ações", 1000, 100)], []));

    private static FinancialAnalyst Create(IAiProvider provider, IMemoryCache cache, bool useSpecialists = true)
    {
        var analyst = TestConfiguration.CreateAnalyst(provider, cache: cache, analysis: o => o.OverviewUsesSpecialists = useSpecialists);
        return analyst;
    }

    [Fact]
    public async Task Cold_overview_generates_the_four_areas_and_receives_the_highlights()
    {
        var provider = new PerSectionAiProvider(PerSectionAiProvider.Default);

        var analysis = await Create(provider, new MemoryCache(new MemoryCacheOptions()))
            .AnalyzeAsync("resumo", OverviewContext, CancellationToken.None);

        Assert.Equal("Resumo final.", analysis.Topics[0]);
        Assert.Equal(5, provider.Calls.Count);
        foreach (var area in new[] { "receitas", "despesas", "metas", "investimentos", "resumo" })
            Assert.Equal(1, provider.CountFor(area));

        var overviewMessage = provider.Calls.Single(c => c.Section == "resumo").Messages[^1].Content;
        Assert.Contains("ANÁLISES DAS OUTRAS ÁREAS", overviewMessage);
        Assert.Contains("- Destaque de despesas", overviewMessage);
        Assert.Contains("- Destaque de investimentos", overviewMessage);
        Assert.Empty(analysis.OverviewHighlights!); // o próprio Resumo não entrega destaques
    }

    [Fact]
    public async Task With_the_tabs_cached_the_overview_makes_a_single_call()
    {
        var provider = new PerSectionAiProvider(PerSectionAiProvider.Default);
        var cache = new MemoryCache(new MemoryCacheOptions());
        var analyst = Create(provider, cache);

        // O usuário já abriu as 4 abas, que mandam exatamente estes contextos.
        foreach (var (section, ctx) in ContextSplitter.Split(OverviewContext))
            await analyst.AnalyzeAsync(section, ctx, CancellationToken.None);
        var before = provider.Calls.Count;

        await analyst.AnalyzeAsync("resumo", OverviewContext, CancellationToken.None);

        Assert.Equal(4, before);
        Assert.Equal(5, provider.Calls.Count);
    }

    [Fact]
    public async Task Failed_area_becomes_unavailable_and_the_overview_is_not_cached()
    {
        var investmentsOffline = true;
        var provider = new PerSectionAiProvider(s => s == "investimentos" && investmentsOffline ? null : PerSectionAiProvider.Default(s));
        var analyst = Create(provider, new MemoryCache(new MemoryCacheOptions()));

        var partial = await analyst.AnalyzeAsync("resumo", OverviewContext, CancellationToken.None);

        Assert.Equal("Resumo final.", partial.Topics[0]);
        var message = provider.Calls.Single(c => c.Section == "resumo").Messages[^1].Content;
        Assert.Contains("Investimentos: análise indisponível agora.", message);

        // Próxima visita: só a área que falhou é gerada de novo, e o Resumo é refeito.
        investmentsOffline = false;
        await analyst.AnalyzeAsync("resumo", OverviewContext, CancellationToken.None);

        Assert.Equal(1, provider.CountFor("despesas"));
        Assert.Equal(2, provider.CountFor("investimentos"));
        Assert.Equal(2, provider.CountFor("resumo"));

        // Agora completo, o Resumo vai para o cache.
        await analyst.AnalyzeAsync("resumo", OverviewContext, CancellationToken.None);
        Assert.Equal(2, provider.CountFor("resumo"));
    }

    [Fact]
    public async Task When_disabled_in_configs_the_overview_makes_one_call_without_areas()
    {
        var provider = new PerSectionAiProvider(PerSectionAiProvider.Default);

        await Create(provider, new MemoryCache(new MemoryCacheOptions()), useSpecialists: false)
            .AnalyzeAsync("resumo", OverviewContext, CancellationToken.None);

        var (section, messages) = Assert.Single(provider.Calls);
        Assert.Equal("resumo", section);
        Assert.DoesNotContain("ANÁLISES DAS OUTRAS ÁREAS", messages[^1].Content);
    }

    [Fact]
    public void Real_system_prompt_asks_for_overview_highlights()
    {
        var p = TestConfiguration.Read<SystemPromptOptions>(SystemPromptOptions.SectionName);

        Assert.Contains("paraOResumo", SystemPromptOptions.JoinLines(p.AnalysisFormat));
        Assert.False(string.IsNullOrWhiteSpace(p.AreasHeader));
    }
}
