// =====================================================================
// FACT SHEET BUILDER TESTS (as contas e os textos da folha de fatos)
// =====================================================================

using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Facts;

namespace MyFinance.Tests.Ai;

public class FactSheetBuilderTests
{
    private static TransactionSummary ExpenseSummary(decimal total, PreviousPeriod? previous, params CategoryTotal[] categories) =>
        new(total, categories.Length, [.. categories], previous);

    [Fact]
    public void Formats_amounts_in_reais_and_pt_br_percentages()
    {
        Assert.Equal("R$ 1.234,50", FactSheetBuilder.Reais(1234.5m));
        Assert.Equal("-R$ 10,00", FactSheetBuilder.Reais(-10m));
        Assert.Equal("+18,5%", FactSheetBuilder.Percent(18.5m, withSign: true));
        Assert.Equal("-4%", FactSheetBuilder.Percent(-4m, withSign: true));
    }

    [Fact]
    public void Shows_change_by_category_and_new_category()
    {
        var ctx = new FinancialContext("nov/26", Expenses: ExpenseSummary(1200, new PreviousPeriod(1000, [new("Lazer", 400, 100)]),
            new("Lazer", 500, 41.7m), new("Pets", 700, 58.3m)));

        var factSheet = FactSheetBuilder.Build(ctx);

        Assert.Contains("Variação contra o período anterior: +20%", factSheet);
        Assert.Contains("Lazer: R$ 500,00 (41,7% do total); antes R$ 400,00, variação +25%", factSheet);
        Assert.Contains("Pets: R$ 700,00 (58,3% do total); categoria NOVA", factSheet);
    }

    [Fact]
    public void Month_in_progress_uses_proportional_comparison_and_projection()
    {
        var ctx = new FinancialContext("dez/26", new MonthInProgress(15, 30),
            Expenses: ExpenseSummary(600, new PreviousPeriod(1000, []), new CategoryTotal("Mercado", 600, 100)));

        var factSheet = FactSheetBuilder.Build(ctx);

        Assert.Contains("dia 15 de 30", factSheet);
        Assert.Contains("Mês anterior até o mesmo dia (proporcional): R$ 500,00", factSheet);
        Assert.Contains("Ritmo contra o mês anterior, na mesma altura: +20%", factSheet);
        Assert.Contains("(ESTIMATIVA): R$ 1.200,00", factSheet);
        Assert.DoesNotContain("Variação contra o período anterior", factSheet);
    }

    [Fact]
    public void Goals_show_the_needed_contribution_and_whether_the_surplus_covers_it()
    {
        var ctx = new FinancialContext("dez/26", AverageMonthlySurplus: 1000,
            Goals: [new GoalContext("Viagem", 6000, 1200, "2027-12", 12)]);

        var factSheet = FactSheetBuilder.Build(ctx);

        Assert.Contains("precisa de R$ 400,00 por mês", factSheet);
        Assert.Contains("COBRE os aportes, com folga de R$ 600,00", factSheet);
    }
}
