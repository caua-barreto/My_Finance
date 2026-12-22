// =====================================================================
// TICKER RULES TESTS (reconhecer B3 e moedas)
// =====================================================================

using MyFinance.Domain.Investments;
using MyFinance.Infrastructure.Quotes;

namespace MyFinance.Tests.Quotes;

public class TickerRulesTests
{
    [Theory]
    [InlineData("PETR4", true)]
    [InlineData("TAEE11", true)]
    [InlineData("PETR4F", true)]
    [InlineData("AAPL34", true)]
    [InlineData("AAPL", false)]
    [InlineData("USD", false)]
    [InlineData("TESOURO SELIC 2031", false)]
    public void Recognizes_B3_tickers(string ticker, bool expected) =>
        Assert.Equal(expected, TickerRules.IsB3(ticker));

    [Theory]
    [InlineData("WEGE3", "WEGE3.SA")]
    [InlineData("USD", "USDBRL=X")]
    [InlineData("AAPL", "AAPL")]
    public void Builds_the_Yahoo_symbol(string ticker, string expected) =>
        Assert.Equal(expected, YahooQuoteSource.ToYahooSymbol(ticker));
}
