// =====================================================================
// IN FLIGHT CALLS TESTS (pedidos iguais compartilham uma chamada só)
// =====================================================================

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.Common;

public class InFlightCallsTests
{
    private static readonly FinancialContext Context = new("dez/26", Expenses: new(100, 1, [new("Lazer", 100, 100)], null));

    [Fact]
    public async Task Two_equal_simultaneous_requests_call_the_model_once()
    {
        var provider = new HeldAiProvider();
        var shared = new AnalysisInFlightCalls();
        var cache = new MemoryCache(new MemoryCacheOptions());
        // Dois "requests" diferentes (FinancialAnalyst é scoped), mesmo singleton e mesmo cache.
        var a = TestConfiguration.CreateAnalyst(provider, shared, cache: cache).AnalyzeAsync("despesas", Context, CancellationToken.None);
        var b = TestConfiguration.CreateAnalyst(provider, shared, cache: cache).AnalyzeAsync("despesas", Context, CancellationToken.None);

        await WaitUntil(() => provider.Calls >= 1);
        provider.Response.SetResult("""{ "topicos": ["Uma vez só."] }""");
        var results = await Task.WhenAll(a, b);

        Assert.Equal(1, provider.Calls);
        Assert.Same(results[0], results[1]);
        Assert.Equal(0, shared.Count);
    }

    [Fact]
    public async Task Failure_is_not_kept_and_the_next_request_retries()
    {
        var shared = new AnalysisInFlightCalls();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var failing = new HeldAiProvider();
        failing.Response.SetException(new AiProviderException("fora do ar"));
        await Assert.ThrowsAsync<AiProviderException>(() =>
            TestConfiguration.CreateAnalyst(failing, shared, cache: cache).AnalyzeAsync("despesas", Context, CancellationToken.None));

        var ok = new HeldAiProvider();
        ok.Response.SetResult("""{ "topicos": ["Voltou."] }""");
        var analysis = await TestConfiguration.CreateAnalyst(ok, shared, cache: cache).AnalyzeAsync("despesas", Context, CancellationToken.None);

        Assert.Equal("Voltou.", analysis.Topics[0]);
        Assert.Equal(1, ok.Calls);
    }

    [Fact]
    public async Task Cancelling_one_request_does_not_break_the_other()
    {
        var provider = new HeldAiProvider();
        var shared = new AnalysisInFlightCalls();
        var cache = new MemoryCache(new MemoryCacheOptions());
        using var cancellation = new CancellationTokenSource();

        var quitter = TestConfiguration.CreateAnalyst(provider, shared, cache: cache).AnalyzeAsync("despesas", Context, cancellation.Token);
        var patient = TestConfiguration.CreateAnalyst(provider, shared, cache: cache).AnalyzeAsync("despesas", Context, CancellationToken.None);
        await WaitUntil(() => provider.Calls >= 1);

        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => quitter);

        provider.Response.SetResult("""{ "topicos": ["Chegou."] }""");
        Assert.Equal("Chegou.", (await patient).Topics[0]);
        Assert.Equal(1, provider.Calls);
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++) await Task.Delay(10);
        Assert.True(condition(), "A condição não foi atingida a tempo.");
    }
}
