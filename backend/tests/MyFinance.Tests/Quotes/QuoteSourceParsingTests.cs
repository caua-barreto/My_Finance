// =====================================================================
// QUOTE SOURCE PARSING TESTS (ler as respostas da brapi e do Yahoo)
// =====================================================================

using MyFinance.Application.Quotes;
using MyFinance.Infrastructure.Quotes;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.Quotes;

public class QuoteSourceParsingTests
{
    [Fact]
    public void Reads_the_brapi_v2_response()
    {
        var c = BrapiQuoteSource.Parse(SampleResponses.BrapiPetr4, "PETR4")!;
        Assert.Equal(40.69m, c.Price);
        Assert.Equal("BRL", c.Currency);
        Assert.Equal(1.5m, c.DayChangePercentage);
        Assert.Equal("Petroleo Brasileiro SA Pfd", c.Name);
        Assert.Equal(new DateTimeOffset(2026, 12, 18, 21, 0, 0, TimeSpan.Zero), c.QuotedAt);
        Assert.Equal("brapi", c.Source);
    }

    [Fact]
    public void Brapi_without_results_is_null() => Assert.Null(BrapiQuoteSource.Parse(SampleResponses.BrapiEmpty, "XPTO3"));

    [Fact]
    public void Reads_the_Yahoo_response_and_computes_the_change()
    {
        var c = YahooQuoteSource.Parse(SampleResponses.Yahoo("AAPL", 337.76m, 328.73m, "USD", "Apple Inc."), "AAPL")!;
        Assert.Equal(337.76m, c.Price);
        Assert.Equal("USD", c.Currency);
        Assert.Equal(2.75m, c.DayChangePercentage);
        Assert.Equal("yahoo", c.Source);
    }

    [Theory]
    [InlineData("stock", "stock", "Ações")]
    [InlineData("stock", "unit", "Ações")]
    [InlineData("fund", "fii", "Fundos imobiliários")]
    [InlineData("fund", "etf", "ETFs")]
    [InlineData("bdr", "bdr", "Internacional")]
    public void Classifies_by_brapi_type(string type, string subType, string expected) =>
        Assert.Equal(expected, BrapiAssetClassifier.MapType(type, subType));

    [Fact]
    public void Classifier_uses_only_the_exact_symbol() =>
        Assert.Equal("ETFs", BrapiAssetClassifier.Parse(SampleResponses.Tickers("HASH11", "fund", "etf"), "HASH11"));
}
