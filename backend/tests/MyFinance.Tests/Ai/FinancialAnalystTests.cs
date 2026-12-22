// =====================================================================
// FINANCIAL ANALYST TESTS (cache e nova tentativa)
// =====================================================================

using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.Ai;

public class FinancialAnalystTests
{
    private class FakeAiProvider(params string[] responses) : IAiProvider
    {
        private int _index;
        public int Calls => _index;
        public bool IsConfigured => true;
        public Task<string> CompleteAsync(IReadOnlyList<AiMessage> messages, bool json, CancellationToken ct)
        {
            var i = Interlocked.Increment(ref _index) - 1;
            return Task.FromResult(responses[Math.Min(i, responses.Length - 1)]);
        }
    }

    private static FinancialAnalyst Create(IAiProvider provider) => TestConfiguration.CreateAnalyst(provider);

    private static readonly FinancialContext Context = new("dez/26", Expenses: new(100, 1, [new("Lazer", 100, 100)], null));

    [Fact]
    public async Task Same_context_uses_the_cache()
    {
        var provider = new FakeAiProvider("""{ "topicos": ["Texto."] }""");
        var analyst = Create(provider);

        await analyst.AnalyzeAsync("despesas", Context, CancellationToken.None);
        var second = await analyst.AnalyzeAsync("despesas", Context, CancellationToken.None);

        Assert.Equal(1, provider.Calls);
        Assert.Equal("Texto.", second.Topics[0]);
    }

    [Fact]
    public async Task Retries_once_when_the_json_is_broken()
    {
        var provider = new FakeAiProvider("quebrado", """{ "topicos": ["Certo."] }""");

        var analysis = await Create(provider).AnalyzeAsync("despesas", Context, CancellationToken.None);

        Assert.Equal(2, provider.Calls);
        Assert.Equal("Certo.", analysis.Topics[0]);
    }
}
