// =====================================================================
// YAHOO QUOTE SOURCE (Yahoo Finance: reserva da B3 e fonte de EUA e moedas)
//
// CAMADA:    Infrastructure (fala com o mundo de fora).
// USADO POR: QuoteService, por IQuoteSource
//
// GET {BaseUrlYahoo}/v8/finance/chart/{símbolo}?range=1d&interval=1d
//   WEGE3 → WEGE3.SA   ·   USD → USDBRL=X   ·   AAPL → AAPL
//
// API não oficial: pode mudar sem aviso. Por isso é reserva, não a principal da B3.
// =====================================================================

using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MyFinance.Application.Quotes;
using MyFinance.Domain.Investments;

namespace MyFinance.Infrastructure.Quotes;

public class YahooQuoteSource(IHttpClientFactory httpClientFactory, IOptionsMonitor<QuoteOptions> options) : IQuoteSource
{
    public const string ClientName = "yahoo";

    public string Name => "yahoo";

    public bool Supports(string ticker) => !string.IsNullOrWhiteSpace(ticker);

    public async Task<Quote?> FetchAsync(string ticker, CancellationToken ct)
    {
        var o = options.CurrentValue;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(o.TimeoutSeconds));

        var symbol = Uri.EscapeDataString(ToYahooSymbol(ticker));
        var url = $"{o.BaseUrlYahoo.TrimEnd('/')}/v8/finance/chart/{symbol}?range=1d&interval=1d";

        HttpResponseMessage response;
        try
        {
            response = await httpClientFactory.CreateClient(ClientName).GetAsync(url, timeout.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            throw new QuoteSourceUnavailableException("Yahoo não respondeu.", ex);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            if (!response.IsSuccessStatusCode)
                throw new QuoteSourceUnavailableException($"Yahoo respondeu {(int)response.StatusCode}.");
            return Parse(await response.Content.ReadAsStringAsync(timeout.Token), ticker);
        }
    }

    /// <summary>Lê chart.result[0].meta.</summary>
    public static Quote? Parse(string json, string ticker)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("chart", out var chart)
            || !chart.TryGetProperty("result", out var result)
            || result.ValueKind != JsonValueKind.Array || result.GetArrayLength() == 0
            || !result[0].TryGetProperty("meta", out var m)
            || !m.TryGetProperty("regularMarketPrice", out var price) || price.ValueKind != JsonValueKind.Number)
            return null;

        var current = price.GetDecimal();
        decimal? change = m.TryGetProperty("chartPreviousClose", out var previous) && previous.ValueKind == JsonValueKind.Number && previous.GetDecimal() != 0
            ? Math.Round((current / previous.GetDecimal() - 1) * 100, 2) : null;
        DateTimeOffset? quotedAt = m.TryGetProperty("regularMarketTime", out var h) && h.ValueKind == JsonValueKind.Number
            ? DateTimeOffset.FromUnixTimeSeconds(h.GetInt64()) : null;

        return new Quote(
            Ticker: ticker,
            Name: TextProperty(m, "longName") ?? TextProperty(m, "shortName"),
            Price: current,
            Currency: TextProperty(m, "currency") ?? "USD",
            PriceInReais: null,
            DayChangePercentage: change,
            QuotedAt: quotedAt,
            Source: "yahoo");
    }

    /// <summary>Como o Yahoo chama o ativo: WEGE3 → WEGE3.SA, USD → USDBRL=X, AAPL → AAPL.</summary>
    public static string ToYahooSymbol(string ticker) =>
        TickerRules.IsB3(ticker) ? $"{ticker}.SA" :
        TickerRules.IsCurrency(ticker) ? $"{ticker}BRL=X" :
        ticker;

    private static string? TextProperty(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
