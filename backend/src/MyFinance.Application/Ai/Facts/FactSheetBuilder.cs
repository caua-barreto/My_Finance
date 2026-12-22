// =====================================================================
// FACT SHEET BUILDER (folha de fatos)
//
// O QUE FAZ: faz todas as contas e escreve os números prontos, em pt-BR.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: FinancialAnalyst, ChatAgent
//
// Regra do produto: o C# faz as contas, o modelo só escreve.
// O prompt manda o modelo copiar estes números e nunca calcular por conta própria.
// =====================================================================

using System.Globalization;
using System.Text;
using MyFinance.Application.Ai.Dtos;

namespace MyFinance.Application.Ai.Facts;

public static class FactSheetBuilder
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    // ---------- Formatação ----------

    public static string Reais(decimal amount) =>
        (amount < 0 ? "-R$ " : "R$ ") + Math.Abs(amount).ToString("N2", PtBr);

    public static string Percent(decimal amount, bool withSign = false)
    {
        var text = Math.Abs(amount).ToString("0.#", PtBr) + "%";
        if (!withSign) return (amount < 0 ? "-" : "") + text;
        return amount switch { > 0 => "+" + text, < 0 => "-" + text, _ => text };
    }

    /// <summary>Variação percentual de `anterior` para `atual`; null se não há base.</summary>
    public static decimal? Change(decimal current, decimal previous) =>
        previous == 0 ? null : Math.Round((current - previous) / previous * 100, 1);

    /// <summary>Aporte por mês para completar a meta no prazo.</summary>
    public static decimal MonthlyContribution(GoalContext meta) =>
        Math.Max(0, meta.Target - meta.Saved) / Math.Max(1, meta.MonthsLeft);

    // ---------- Folha de fatos ----------

    public static string Build(FinancialContext ctx)
    {
        var f = new StringBuilder();
        f.AppendLine($"Período analisado: {ctx.Period}");

        if (ctx.MonthInProgress is { } progress)
            f.AppendLine($"O mês ainda está em andamento: dia {progress.Day} de {progress.DaysInMonth}. " +
                         "Comparações com o mês anterior completo NÃO são justas; use as comparações proporcionais abaixo.");

        if (ctx.Income is not null) AppendTransactions(f, "RECEITAS", ctx.Income, ctx.MonthInProgress);
        if (ctx.Expenses is not null) AppendTransactions(f, "DESPESAS", ctx.Expenses, ctx.MonthInProgress);

        if (ctx.Income is not null && ctx.Expenses is not null)
        {
            var balance = ctx.Income.Total - ctx.Expenses.Total;
            f.AppendLine();
            f.AppendLine($"Saldo do período (receitas - despesas): {Reais(balance)}");
            if (ctx.Income.Total > 0)
                f.AppendLine($"Parcela da receita que sobrou: {Percent(Math.Round(balance / ctx.Income.Total * 100, 1))}");
        }

        if (ctx.AverageMonthlySurplus is not null || ctx.AverageMonthlyExpenses is not null)
        {
            f.AppendLine();
            f.AppendLine("MÉDIAS DOS ÚLTIMOS 3 MESES FECHADOS");
            if (ctx.AverageMonthlySurplus is { } s) f.AppendLine($"- Sobra média por mês: {Reais(s)}");
            if (ctx.AverageMonthlyExpenses is { } d) f.AppendLine($"- Despesa média por mês: {Reais(d)}");
        }

        if (ctx.Goals is not null) AppendGoals(f, ctx.Goals, ctx.AverageMonthlySurplus);

        if (!string.IsNullOrWhiteSpace(ctx.Profile))
        {
            f.AppendLine();
            f.AppendLine("SOBRE O USUÁRIO (escrito por ele):");
            f.AppendLine(ctx.Profile.Trim());
        }

        if (ctx.Portfolio is not null) AppendPortfolio(f, ctx.Portfolio);

        if (ctx.Indicators is { } ind && (ind.Dollar ?? ind.Selic ?? ind.Ipca ?? ind.Igpm) is not null)
        {
            f.AppendLine();
            f.AppendLine("INDICADORES ECONÔMICOS");
            // indicador indisponível não entra: melhor omitir que mandar zero
            if (ind.Dollar is { } dollar) f.AppendLine($"- Dólar: {Reais(dollar)}");
            if (ind.Selic is { } selic) f.AppendLine($"- Selic: {Percent(selic)} ao ano");
            if (ind.Ipca is { } ipca) f.AppendLine($"- IPCA acumulado em 12 meses: {Percent(ipca)}");
            if (ind.Igpm is { } igpm) f.AppendLine($"- IGP-M acumulado em 12 meses: {Percent(igpm)}");
        }

        return f.ToString().TrimEnd();
    }

    private static void AppendTransactions(StringBuilder f, string title, TransactionSummary r, MonthInProgress? progress)
    {
        f.AppendLine();
        f.AppendLine(title);
        f.AppendLine($"- Total: {Reais(r.Total)} em {r.Count} lançamento(s)");

        var previousAmounts = r.Previous?.ByCategory.ToDictionary(c => c.Category, c => c.Amount) ?? [];

        if (r.Previous is { } previous)
        {
            f.AppendLine($"- Período anterior completo: {Reais(previous.Total)}");
            if (progress is null)
            {
                if (Change(r.Total, previous.Total) is { } v)
                    f.AppendLine($"- Variação contra o período anterior: {Percent(v, true)} ({Reais(r.Total - previous.Total)})");
            }
            else
            {
                var fraction = (decimal)progress.Day / progress.DaysInMonth;
                var proportional = Math.Round(previous.Total * fraction, 2);
                f.AppendLine($"- Mês anterior até o mesmo dia (proporcional): {Reais(proportional)}");
                if (Change(r.Total, proportional) is { } v)
                    f.AppendLine($"- Ritmo contra o mês anterior, na mesma altura: {Percent(v, true)}");
                var projection = Math.Round(r.Total / fraction, 2);
                f.AppendLine($"- Projeção para o mês inteiro, se o ritmo seguir (ESTIMATIVA): {Reais(projection)}");
            }
        }

        if (r.ByCategory.Count > 0)
        {
            f.AppendLine("- Por categoria (maior para menor):");
            foreach (var c in r.ByCategory.OrderByDescending(c => c.Amount))
            {
                var line = $"  - {c.Category}: {Reais(c.Amount)} ({Percent(Math.Round(c.Percentage, 1))} do total)";
                if (progress is null && previousAmounts.TryGetValue(c.Category, out var before))
                {
                    var v = Change(c.Amount, before);
                    line += v is null ? "" : $"; antes {Reais(before)}, variação {Percent(v.Value, true)}";
                }
                else if (progress is null && r.Previous is not null)
                {
                    line += "; categoria NOVA (não aparecia no período anterior)";
                }
                f.AppendLine(line);
            }
        }

        if (r.Previous is not null)
        {
            var currentCategories = r.ByCategory.Select(c => c.Category).ToHashSet();
            var missing = r.Previous.ByCategory.Where(c => !currentCategories.Contains(c.Category)).ToList();
            if (missing.Count > 0)
                f.AppendLine("- Sem lançamentos agora (tinham no período anterior): " +
                             string.Join(", ", missing.Select(c => $"{c.Category} ({Reais(c.Amount)} antes)")));
        }
    }

    private static void AppendGoals(StringBuilder f, List<GoalContext> goals, decimal? surplus)
    {
        f.AppendLine();
        f.AppendLine("METAS ATUAIS");
        if (goals.Count == 0)
        {
            f.AppendLine("- Nenhuma meta cadastrada.");
            return;
        }

        decimal totalContribution = 0;
        foreach (var m in goals)
        {
            var completed = m.Target > 0 ? Math.Round(m.Saved / m.Target * 100, 1) : 0;
            var contribution = MonthlyContribution(m);
            totalContribution += contribution;
            f.AppendLine($"- {m.Name}: guardado {Reais(m.Saved)} de {Reais(m.Target)} ({Percent(completed)} concluída); " +
                         $"faltam {Reais(Math.Max(0, m.Target - m.Saved))}; prazo {m.Deadline} ({m.MonthsLeft} meses); " +
                         $"precisa de {Reais(Math.Round(contribution, 2))} por mês");
        }

        f.AppendLine($"- Soma dos aportes mensais necessários: {Reais(Math.Round(totalContribution, 2))}");
        if (surplus is { } s)
        {
            var difference = s - totalContribution;
            f.AppendLine(difference >= 0
                ? $"- A sobra média ({Reais(s)}) COBRE os aportes, com folga de {Reais(Math.Round(difference, 2))} por mês"
                : $"- A sobra média ({Reais(s)}) NÃO COBRE os aportes: faltam {Reais(Math.Round(-difference, 2))} por mês");
        }
    }

    private static void AppendPortfolio(StringBuilder f, PortfolioContext c)
    {
        f.AppendLine();
        f.AppendLine("CARTEIRA DE INVESTIMENTOS");
        f.AppendLine($"- Patrimônio atual: {Reais(c.NetWorth)}; total investido: {Reais(c.Invested)}; " +
                     $"ganho: {Reais(c.NetWorth - c.Invested)} ({Percent(Math.Round(c.ReturnPercentage, 1), true)})");

        if (c.Classes.Count > 0)
        {
            f.AppendLine("- Alocação por classe:");
            foreach (var k in c.Classes.OrderByDescending(k => k.Amount))
                f.AppendLine($"  - {k.AssetClass}: {Reais(k.Amount)} ({Percent(Math.Round(k.Percentage, 1))})");
            var largest = c.Classes.MaxBy(k => k.Percentage)!;
            f.AppendLine($"- Maior concentração: {largest.AssetClass}, com {Percent(Math.Round(largest.Percentage, 1))} da carteira");
        }

        if (c.Assets.Count > 0)
        {
            f.AppendLine("- Ativos:");
            foreach (var a in c.Assets.OrderByDescending(a => a.ReturnPercentage))
                f.AppendLine($"  - {a.Name} ({a.AssetClass}): {Reais(a.CurrentValue)}, rendimento {Percent(Math.Round(a.ReturnPercentage, 1), true)}");
            var losing = c.Assets.Where(a => a.ReturnPercentage < 0).Select(a => a.Name).ToList();
            f.AppendLine(losing.Count > 0
                ? $"- Ativos no negativo: {string.Join(", ", losing)}"
                : "- Nenhum ativo no negativo.");
        }
    }
}
