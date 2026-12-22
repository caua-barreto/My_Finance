// =====================================================================
// QUOTE (cotação: o preço de um ativo, de onde veio e se ainda vale)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: QuoteService, PortfolioService, QuoteEndpoints
// =====================================================================

using System.ComponentModel;
using System.Text.Json.Serialization;

namespace MyFinance.Application.Quotes;

public record Quote(
    [property: Description("Ticker como o usuário cadastrou (PETR4, AAPL, USD).")] string Ticker,
    [property: JsonPropertyName("nome"), Description("Nome do ativo, quando a fonte informa.")] string? Name,
    [property: JsonPropertyName("preco"), Description("Preço na moeda original.")] decimal Price,
    [property: JsonPropertyName("moeda"), Description("Moeda do preço (BRL, USD).")] string Currency,
    [property: JsonPropertyName("precoEmReais"), Description("Preço convertido para reais. Nulo se não deu para converter.")] decimal? PriceInReais,
    [property: JsonPropertyName("variacaoDiaPercentual"), Description("Variação no dia, em %.")] decimal? DayChangePercentage,
    [property: JsonPropertyName("horario"), Description("Horário do último negócio, segundo a fonte.")] DateTimeOffset? QuotedAt,
    [property: JsonPropertyName("fonte"), Description("De onde veio o preço: brapi ou yahoo.")] string Source,
    [property: JsonPropertyName("desatualizada"), Description("true quando todas as fontes falharam e este é o último preço guardado.")] bool IsStale = false);
