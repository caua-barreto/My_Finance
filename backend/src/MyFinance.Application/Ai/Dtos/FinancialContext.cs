// =====================================================================
// FINANCIAL CONTEXT (contexto financeiro: o que o frontend envia para a IA)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: FinancialAnalyst, ChatAgent, FactSheetBuilder
//
// Espelha features/ai/data/financial-context.dto.ts do frontend. Cada aba manda
// só as partes que importam para ela; por isso quase tudo é opcional.
// É dado sensível: nunca registrar em log.
// =====================================================================

using System.Text.Json.Serialization;

namespace MyFinance.Application.Ai.Dtos;

public record CategoryTotal(
    [property: JsonPropertyName("categoria")] string Category,
    [property: JsonPropertyName("valor")] decimal Amount,
    [property: JsonPropertyName("percentual")] decimal Percentage);

public record PreviousPeriod(
    decimal Total,
    [property: JsonPropertyName("porCategoria")] List<CategoryTotal> ByCategory);

public record TransactionSummary(
    decimal Total,
    [property: JsonPropertyName("quantidade")] int Count,
    [property: JsonPropertyName("porCategoria")] List<CategoryTotal> ByCategory,
    [property: JsonPropertyName("anterior")] PreviousPeriod? Previous);

public record MonthInProgress(
    [property: JsonPropertyName("dia")] int Day,
    [property: JsonPropertyName("diasNoMes")] int DaysInMonth);

public record GoalContext(
    [property: JsonPropertyName("nome")] string Name,
    [property: JsonPropertyName("alvo")] decimal Target,
    [property: JsonPropertyName("guardado")] decimal Saved,
    [property: JsonPropertyName("prazo")] string Deadline,
    [property: JsonPropertyName("mesesRestantes")] int MonthsLeft);

public record AssetClassTotal(
    [property: JsonPropertyName("classe")] string AssetClass,
    [property: JsonPropertyName("valor")] decimal Amount,
    [property: JsonPropertyName("percentual")] decimal Percentage);

public record AssetContext(
    [property: JsonPropertyName("nome")] string Name,
    [property: JsonPropertyName("classe")] string AssetClass,
    [property: JsonPropertyName("atual")] decimal CurrentValue,
    [property: JsonPropertyName("rendimento")] decimal ReturnPercentage);

public record PortfolioContext(
    [property: JsonPropertyName("patrimonio")] decimal NetWorth,
    [property: JsonPropertyName("investido")] decimal Invested,
    [property: JsonPropertyName("rentabilidade")] decimal ReturnPercentage,
    List<AssetClassTotal> Classes,
    [property: JsonPropertyName("ativos")] List<AssetContext> Assets);

/// <summary>null = indicador indisponível (a linha sai da folha de fatos). IPCA e IGP-M em 12 meses.</summary>
public record IndicatorsContext(
    [property: JsonPropertyName("dolar")] decimal? Dollar,
    decimal? Selic,
    decimal? Ipca,
    decimal? Igpm);

public record FinancialContext(
    [property: JsonPropertyName("periodo")] string Period,
    [property: JsonPropertyName("mesEmAndamento")] MonthInProgress? MonthInProgress = null,
    [property: JsonPropertyName("receitas")] TransactionSummary? Income = null,
    [property: JsonPropertyName("despesas")] TransactionSummary? Expenses = null,
    [property: JsonPropertyName("sobraMediaMensal")] decimal? AverageMonthlySurplus = null,
    [property: JsonPropertyName("despesaMediaMensal")] decimal? AverageMonthlyExpenses = null,
    [property: JsonPropertyName("metas")] List<GoalContext>? Goals = null,
    [property: JsonPropertyName("perfil")] string? Profile = null,
    [property: JsonPropertyName("carteira")] PortfolioContext? Portfolio = null,
    [property: JsonPropertyName("indicadores")] IndicatorsContext? Indicators = null);
