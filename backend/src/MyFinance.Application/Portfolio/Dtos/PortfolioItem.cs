// =====================================================================
// PORTFOLIO ITEM (um ativo da carteira, já com as contas feitas)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: PortfolioService, QuoteEndpoints
// =====================================================================

using System.ComponentModel;
using System.Text.Json.Serialization;

namespace MyFinance.Application.Portfolio.Dtos;

public record PortfolioItem(
    int Id,
    [property: JsonPropertyName("nome"), Description("Nome exibido: o ticker ou o nome do título.")] string Name,
    string? Ticker,
    [property: JsonPropertyName("classe"), Description("Ações, Fundos imobiliários, ETFs, Internacional ou Renda fixa.")] string AssetClass,
    [property: JsonPropertyName("quantidade")] decimal Quantity,
    [property: JsonPropertyName("precoMedio")] decimal AveragePrice,
    [property: JsonPropertyName("investido"), Description("Quantidade × preço médio.")] decimal Invested,
    [property: JsonPropertyName("precoAtual"), Description("Preço atual em reais; nulo na renda fixa ou sem cotação.")] decimal? CurrentPrice,
    [property: JsonPropertyName("atual"), Description("Valor de hoje em reais.")] decimal CurrentValue,
    [property: JsonPropertyName("rendimento"), Description("Rentabilidade em %, sobre o investido.")] decimal ReturnPercentage,
    [property: JsonPropertyName("fonte"), Description("brapi, yahoo, valor aplicado ou sem cotação.")] string Source,
    [property: JsonPropertyName("horario")] DateTimeOffset? QuotedAt,
    [property: JsonPropertyName("desatualizada"), Description("true quando o preço não é o atual.")] bool IsStale);
