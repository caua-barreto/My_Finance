// =====================================================================
// CONTEXT SPLITTER (divisor de contexto)
//
// O QUE FAZ: separa os dados do Resumo em 4 contextos de área.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: FinancialAnalyst
//
// Cada parte sai no MESMO formato que a aba envia. Assim a sub-análise do
// Resumo e a análise da aba têm a mesma chave de cache: quem já abriu
// Despesas não paga de novo por ela no Resumo (e vice-versa).
//
// Os textos de período abaixo precisam bater com os do frontend:
//   features/goals       → 'os últimos 3 meses'
//   features/investments → 'a carteira atual'
// Se não baterem, nada quebra: só se perde o reaproveitamento do cache.
// =====================================================================

using MyFinance.Application.Ai.Dtos;

namespace MyFinance.Application.Ai.Analysis;

public static class ContextSplitter
{
    public const string GoalsPeriod = "os últimos 3 meses";
    public const string PortfolioPeriod = "a carteira atual";

    /// <summary>Contexto de cada área presente no contexto do Resumo.</summary>
    public static Dictionary<string, FinancialContext> Split(FinancialContext overview)
    {
        var areas = new Dictionary<string, FinancialContext>();

        if (overview.Income is not null)
            areas["receitas"] = new FinancialContext(overview.Period, overview.MonthInProgress, Income: overview.Income);

        if (overview.Expenses is not null)
            areas["despesas"] = new FinancialContext(overview.Period, overview.MonthInProgress, Expenses: overview.Expenses);

        if (overview.Goals is not null)
            areas["metas"] = new FinancialContext(GoalsPeriod,
                AverageMonthlySurplus: overview.AverageMonthlySurplus,
                AverageMonthlyExpenses: overview.AverageMonthlyExpenses,
                Goals: overview.Goals,
                Profile: overview.Profile);

        if (overview.Portfolio is not null)
            areas["investimentos"] = new FinancialContext(PortfolioPeriod,
                Portfolio: overview.Portfolio,
                Indicators: overview.Indicators);

        return areas;
    }
}
