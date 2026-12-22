// =====================================================================
// BRAPI ASSET CLASSIFIER (classificador de ativos)
//
// O QUE FAZ: descobre se um ticker é ação, FII, ETF ou BDR.
// CAMADA:    Infrastructure (fala com o mundo de fora).
// USADO POR: PortfolioService, por IAssetClassifier
//
// Usa a busca da brapi, que não pede token:
//   GET {BaseUrlBrapi}/api/v2/tickers?search=HASH11&limit=5
//   stock → Ações · fund/fii → Fundos imobiliários · fund/etf → ETFs · bdr → Internacional
// Fora da B3 (AAPL, USD) é sempre Internacional. Resultado guardado por 7 dias.
// =====================================================================

using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using MyFinance.Application.Quotes;
using MyFinance.Domain.Investments;

namespace MyFinance.Infrastructure.Quotes;

public class BrapiAssetClassifier(
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    IOptionsMonitor<QuoteOptions> options,
    ILogger<BrapiAssetClassifier> log) : IAssetClassifier
{
    public async Task<string> GetClassAsync(string ticker, CancellationToken ct)
    {
        var t = TickerRules.Normalize(ticker);
        if (!TickerRules.IsB3(t)) return AssetClasses.International;
        if (cache.TryGetValue($"classe:{t}", out string? cached) && cached is not null) return cached;

        var o = options.CurrentValue;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(o.TimeoutSeconds));
            var url = $"{o.BaseUrlBrapi.TrimEnd('/')}/api/v2/tickers?search={Uri.EscapeDataString(t)}&limit=5";
            using var response = await httpClientFactory.CreateClient(BrapiQuoteSource.ClientName).GetAsync(url, timeout.Token);
            if (response.IsSuccessStatusCode && Parse(await response.Content.ReadAsStringAsync(timeout.Token), t) is { } assetClass)
            {
                cache.Set($"classe:{t}", assetClass, TimeSpan.FromDays(7));
                return assetClass;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            log.LogWarning("Não deu para classificar {Ticker} ({Motivo}). Usando Ações por enquanto.", t, ex.Message);
        }
        return AssetClasses.Stocks; // não vai para o cache: a próxima busca tenta de novo
    }

    public static string? Parse(string json, string ticker)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("results", out var results)) return null;
        foreach (var r in results.EnumerateArray())
        {
            if (!string.Equals(r.TryGetProperty("symbol", out var s) ? s.GetString() : null, ticker, StringComparison.OrdinalIgnoreCase))
                continue;
            var type = r.TryGetProperty("assetType", out var a) ? a.GetString()?.ToLowerInvariant() : null;
            var subType = r.TryGetProperty("subType", out var b) ? b.GetString()?.ToLowerInvariant() : null;
            return MapType(type, subType);
        }
        return null;
    }

    public static string MapType(string? type, string? subType) => (type, subType) switch
    {
        ("bdr", _) => AssetClasses.International,
        ("fund", "etf") => AssetClasses.Etfs,
        ("fund", _) => AssetClasses.RealEstateFunds, // fii, fiagro e outros fundos listados
        _ => AssetClasses.Stocks,          // stock (ações e units) e o que vier de novo
    };
}
