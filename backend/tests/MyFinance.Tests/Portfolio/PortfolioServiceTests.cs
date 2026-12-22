// =====================================================================
// PORTFOLIO SERVICE TESTS (carteira com preço atual)
// =====================================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using MyFinance.Application.Portfolio;
using MyFinance.Application.Portfolio.Dtos;
using MyFinance.Application.Quotes;
using MyFinance.Domain.Investments;
using MyFinance.Infrastructure.Data;
using MyFinance.Infrastructure.Quotes;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.Portfolio;

public class PortfolioServiceTests
{
    [Fact]
    public async Task Values_equities_by_price_and_fixed_income_by_invested_amount()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:").Options;
        await using var db = new AppDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        db.Equities.Add(new Equity { Ticker = "PETR4", Quantity = 100, AveragePrice = 30m, Type = InvestmentType.Equity });
        db.FixedIncomes.Add(new FixedIncome { Ticker = "LCI BTG 2027", Quantity = 5, AveragePrice = 1000m, Type = InvestmentType.FixedIncome });
        await db.SaveChangesAsync();

        var factory = new FakeHttpClientFactory(r => r.RequestUri!.ToString().Contains("/tickers")
            ? QuoteTestSetup.Json(SampleResponses.Tickers("PETR4", "stock", "stock"))
            : QuoteTestSetup.Json(SampleResponses.BrapiPetr4));
        var monitor = new FixedOptionsMonitor<QuoteOptions>(QuoteTestSetup.Options());
        var cache = new MemoryCache(new MemoryCacheOptions());
        var (service, _) = QuoteTestSetup.Create(factory, monitor.CurrentValue, cache);
        var classifier = new BrapiAssetClassifier(factory, cache, monitor, NullLogger<BrapiAssetClassifier>.Instance);

        var items = await new PortfolioService(db, service, classifier).BuildAsync(CancellationToken.None);

        var lci = items.Single(i => i.AssetClass == "Renda fixa");
        Assert.Equal(5000m, lci.CurrentValue);
        Assert.Equal("valor aplicado", lci.Source);

        var petr = items.Single(i => i.Ticker == "PETR4");
        Assert.Equal("Ações", petr.AssetClass);
        Assert.Equal(3000m, petr.Invested);
        Assert.Equal(4069m, petr.CurrentValue);
        Assert.Equal(35.63m, petr.ReturnPercentage);
        Assert.Equal("brapi", petr.Source);
        Assert.Equal(lci, items[0]); // maior valor primeiro
    }
}
