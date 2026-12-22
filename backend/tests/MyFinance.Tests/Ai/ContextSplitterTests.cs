// =====================================================================
// CONTEXT SPLITTER TESTS (o Resumo separado em 4 áreas)
// =====================================================================

using System.Text.Json;
using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Dtos;

namespace MyFinance.Tests.Ai;

public class ContextSplitterTests
{
    private static readonly TransactionSummary Month = new(100, 2, [new("Lazer", 100, 100)], new PreviousPeriod(80, []));
    private static readonly PortfolioContext Portfolio = new(1000, 900, 11.1m, [new("Ações", 1000, 100)], []);
    private static readonly IndicatorsContext Indicators = new(5.4m, 14.25m, 4.7m, 3.9m);
    private static readonly List<GoalContext> Goals = [new("Viagem", 6000, 1200, "2027-12", 12)];

    private static FinancialContext OverviewContext() => new(
        "dez/26", new MonthInProgress(19, 31), Month, Month, 500, 3000, Goals, "Moro sozinho.", Portfolio, Indicators);

    private static string Json(FinancialContext c) => JsonSerializer.Serialize(c);

    [Fact]
    public void Splits_into_four_areas_in_the_same_format_the_tabs_send()
    {
        var areas = ContextSplitter.Split(OverviewContext());

        // O que cada aba do frontend manda (painel-transacoes.ts, metas.ts, investimentos.ts).
        Assert.Equal(Json(new("dez/26", new MonthInProgress(19, 31), Expenses: Month)), Json(areas["despesas"]));
        Assert.Equal(Json(new("dez/26", new MonthInProgress(19, 31), Income: Month)), Json(areas["receitas"]));
        Assert.Equal(Json(new("os últimos 3 meses", AverageMonthlySurplus: 500, AverageMonthlyExpenses: 3000, Goals: Goals, Profile: "Moro sozinho.")),
            Json(areas["metas"]));
        Assert.Equal(Json(new("a carteira atual", Portfolio: Portfolio, Indicators: Indicators)), Json(areas["investimentos"]));
    }

    [Fact]
    public void Area_without_data_is_not_generated()
    {
        var areas = ContextSplitter.Split(new FinancialContext("dez/26", Expenses: Month));

        Assert.Equal(["despesas"], areas.Keys);
    }
}
