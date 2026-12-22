// =====================================================================
// QUOTE TEST SETUP (monta o QuoteService com fontes falsas)
// =====================================================================

using System.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using MyFinance.Application.Quotes;
using MyFinance.Infrastructure.Quotes;

namespace MyFinance.Tests.Support;

internal static class QuoteTestSetup
{
    public static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };

    public static QuoteOptions Options(string? token = "token-de-teste") => new() { BrapiToken = token };

    public static (QuoteService Service, BrapiQuoteSource Brapi) Create(FakeHttpClientFactory factory, QuoteOptions? options = null, IMemoryCache? cache = null)
    {
        var monitor = new FixedOptionsMonitor<QuoteOptions>(options ?? Options());
        var brapi = new BrapiQuoteSource(factory, monitor, new FixedClock(), NullLogger<BrapiQuoteSource>.Instance);
        var yahoo = new YahooQuoteSource(factory, monitor);
        var service = new QuoteService([brapi, yahoo], cache ?? new MemoryCache(new MemoryCacheOptions()),
            monitor, NullLogger<QuoteService>.Instance);
        return (service, brapi);
    }
}
