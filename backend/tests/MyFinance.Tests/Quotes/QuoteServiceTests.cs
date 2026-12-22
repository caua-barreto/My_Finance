// =====================================================================
// QUOTE SERVICE TESTS (ordem das fontes, cache e câmbio)
// =====================================================================

using System.Net;
using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Quotes;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.Quotes;

public class QuoteServiceTests
{
    [Fact]
    public async Task B3_goes_to_brapi_with_the_token_in_the_header()
    {
        var factory = new FakeHttpClientFactory(_ => QuoteTestSetup.Json(SampleResponses.BrapiPetr4));
        var (service, _) = QuoteTestSetup.Create(factory);

        var c = await service.GetAsync("petr4", CancellationToken.None);

        Assert.Equal("brapi", c!.Source);
        Assert.Equal(40.69m, c.PriceInReais);
        var request = Assert.Single(factory.Requests);
        Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        Assert.DoesNotContain("token", request.RequestUri!.Query); // nunca na URL
    }

    [Fact]
    public async Task Without_token_uses_Yahoo()
    {
        var factory = new FakeHttpClientFactory(r => QuoteTestSetup.Json(SampleResponses.Yahoo("WEGE3.SA", 47.31m, 47m)));
        var (service, _) = QuoteTestSetup.Create(factory, QuoteTestSetup.Options(token: null));

        var c = await service.GetAsync("WEGE3", CancellationToken.None);

        Assert.Equal("yahoo", c!.Source);
        Assert.Equal(0, factory.CountFor("brapi"));
        Assert.Contains("WEGE3.SA", factory.Requests.Single().RequestUri!.ToString());
    }

    [Fact]
    public async Task Error_429_pauses_brapi_and_uses_Yahoo()
    {
        var factory = new FakeHttpClientFactory(r => r.RequestUri!.Host.Contains("brapi")
            ? QuoteTestSetup.Json("""{"error":true}""", HttpStatusCode.TooManyRequests)
            : QuoteTestSetup.Json(SampleResponses.Yahoo("X.SA", 10m, 10m)));
        var (service, brapi) = QuoteTestSetup.Create(factory);

        var first = await service.GetAsync("PETR4", CancellationToken.None);
        var second = await service.GetAsync("VALE3", CancellationToken.None);

        Assert.Equal("yahoo", first!.Source);
        Assert.Equal("yahoo", second!.Source);
        Assert.Equal(1, factory.CountFor("brapi")); // pausada: o segundo nem tenta
        Assert.True(brapi.PausedUntil > new FixedClock().GetUtcNow());
    }

    [Fact]
    public async Task Quota_almost_over_pauses_brapi_after_the_response()
    {
        var factory = new FakeHttpClientFactory(r =>
        {
            if (!r.RequestUri!.Host.Contains("brapi")) return QuoteTestSetup.Json(SampleResponses.Yahoo("X.SA", 10m, 10m));
            var response = QuoteTestSetup.Json(SampleResponses.BrapiPetr4);
            response.Headers.Add("RateLimit-Limit", "1000");
            response.Headers.Add("RateLimit-Remaining", "12"); // abaixo da reserva (30)
            response.Headers.Add("RateLimit-Reset", "86400");
            return response;
        });
        var (service, _) = QuoteTestSetup.Create(factory);

        var first = await service.GetAsync("PETR4", CancellationToken.None);
        var second = await service.GetAsync("VALE3", CancellationToken.None);

        Assert.Equal("brapi", first!.Source); // esta ainda veio
        Assert.Equal("yahoo", second!.Source);  // a próxima já vai para o Yahoo
    }

    [Fact]
    public async Task Short_limit_window_does_not_pause_brapi()
    {
        var factory = new FakeHttpClientFactory(_ =>
        {
            var response = QuoteTestSetup.Json(SampleResponses.BrapiPetr4);
            response.Headers.Add("RateLimit-Limit", "20");
            response.Headers.Add("RateLimit-Remaining", "19");
            return response;
        });
        var (service, _) = QuoteTestSetup.Create(factory);

        await service.GetAsync("PETR4", CancellationToken.None);
        var second = await service.GetAsync("VALE3", CancellationToken.None);

        Assert.Equal("brapi", second!.Source);
    }

    [Fact]
    public async Task Cache_avoids_a_new_call_and_simultaneous_requests_become_one()
    {
        var factory = new FakeHttpClientFactory(_ => QuoteTestSetup.Json(SampleResponses.BrapiPetr4));
        var (service, _) = QuoteTestSetup.Create(factory);

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => service.GetAsync("PETR4", CancellationToken.None)));
        await service.GetAsync("PETR4", CancellationToken.None);

        Assert.Single(factory.Requests);
    }

    [Fact]
    public async Task When_everything_fails_returns_the_last_price_marked_as_stale()
    {
        var shouldFail = false;
        var factory = new FakeHttpClientFactory(_ => shouldFail
            ? new HttpResponseMessage(HttpStatusCode.InternalServerError)
            : QuoteTestSetup.Json(SampleResponses.BrapiPetr4));
        var options = QuoteTestSetup.Options();
        options.CacheMinutes = 0; // sem cache curto: força buscar de novo
        var (service, _) = QuoteTestSetup.Create(factory, options);

        var fresh = await service.GetAsync("PETR4", CancellationToken.None);
        shouldFail = true;
        var stale = await service.GetAsync("PETR4", CancellationToken.None);

        Assert.False(fresh!.IsStale);
        Assert.True(stale!.IsStale);
        Assert.Equal(40.69m, stale.Price);
    }

    [Fact]
    public async Task Price_in_dollars_is_converted_to_reais()
    {
        var factory = new FakeHttpClientFactory(r => r.RequestUri!.ToString().Contains("USDBRL")
            ? QuoteTestSetup.Json(SampleResponses.Yahoo("USDBRL=X", 5.5m, 5.5m, "BRL"))
            : QuoteTestSetup.Json(SampleResponses.Yahoo("AAPL", 300m, 300m, "USD")));
        var (service, _) = QuoteTestSetup.Create(factory);

        var apple = await service.GetAsync("AAPL", CancellationToken.None);
        var dollar = await service.GetAsync("USD", CancellationToken.None);

        Assert.Equal(1650m, apple!.PriceInReais);
        Assert.Equal(5.5m, dollar!.PriceInReais);
        Assert.Equal(1, factory.CountFor("USDBRL")); // o câmbio também vem do cache
    }

    [Fact]
    public async Task Unknown_ticker_is_left_out_of_the_list()
    {
        var factory = new FakeHttpClientFactory(r => r.RequestUri!.Host.Contains("brapi")
            ? QuoteTestSetup.Json(SampleResponses.BrapiEmpty)
            : new HttpResponseMessage(HttpStatusCode.NotFound));
        var (service, _) = QuoteTestSetup.Create(factory);

        var list = await service.GetManyAsync(["XPTO3"], CancellationToken.None);

        Assert.Empty(list);
    }
}
