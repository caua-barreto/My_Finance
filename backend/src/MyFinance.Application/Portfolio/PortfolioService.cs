// =====================================================================
// PORTFOLIO SERVICE (carteira calculada)
//
// O QUE FAZ: junta o que está no banco (quantidade, preço médio) com o preço atual.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: QuoteEndpoints (GET /api/carteira)
//
// CÁLCULO:
//   Renda variável: atual = quantidade × preço em reais.
//   Renda fixa:     atual = valor aplicado (o cálculo pelo CDI/IPCA é outra etapa).
// Sem cotação nenhuma, o ativo aparece pelo valor aplicado e marcado como desatualizado.
// =====================================================================

using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Abstractions;
using MyFinance.Application.Portfolio.Dtos;
using MyFinance.Application.Quotes;
using MyFinance.Domain.Investments;

namespace MyFinance.Application.Portfolio;

public class PortfolioService(IAppDbContext db, QuoteService quotes, IAssetClassifier classifier)
{
    public async Task<List<PortfolioItem>> BuildAsync(CancellationToken ct)
    {
        var investments = await db.Investments.AsNoTracking().ToListAsync(ct);
        var items = await Task.WhenAll(investments.Select(i => i switch
        {
            Equity e => BuildEquityAsync(e, ct),
            _ => Task.FromResult(BuildFixedIncome(i)),
        }));
        return items.OrderByDescending(i => i.CurrentValue).ToList();
    }

    private async Task<PortfolioItem> BuildEquityAsync(Equity e, CancellationToken ct)
    {
        var ticker = TickerRules.Normalize(e.Ticker ?? "");
        var invested = e.Quantity * e.AveragePrice;
        var quote = quotes.GetAsync(ticker, ct);
        var assetClass = classifier.GetClassAsync(ticker, ct);
        await Task.WhenAll(quote, assetClass);
        var c = await quote;

        if (c?.PriceInReais is not { } price)
            return new(e.Id, ticker, ticker, await assetClass, e.Quantity, e.AveragePrice, invested,
                null, invested, 0, "sem cotação", c?.QuotedAt, true);

        var current = Math.Round(e.Quantity * price, 2);
        return new(e.Id, ticker, ticker, await assetClass, e.Quantity, e.AveragePrice, invested,
            price, current, ReturnPercentage(invested, current), c.Source, c.QuotedAt, c.IsStale);
    }

    private static PortfolioItem BuildFixedIncome(Investment i)
    {
        var invested = i.Quantity * i.AveragePrice;
        return new(i.Id, i.Ticker ?? "Renda fixa", null, AssetClasses.FixedIncome, i.Quantity, i.AveragePrice,
            invested, null, invested, 0, "valor aplicado", null, false);
    }

    private static decimal ReturnPercentage(decimal invested, decimal current) =>
        invested == 0 ? 0 : Math.Round((current - invested) / invested * 100, 2);
}
