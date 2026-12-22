// =====================================================================
// QUOTE ENDPOINTS (rotas de cotações e carteira)
//
// CAMADA:    Api (entrada HTTP: recebe, chama o serviço e responde).
//
//   GET /api/cotacoes?tickers=PETR4,AAPL,USD  → preço atual de cada ticker
//   GET /api/carteira                         → investimentos do banco com o preço atual
// =====================================================================

using MyFinance.Api.Contracts;
using MyFinance.Application.Portfolio;
using MyFinance.Application.Portfolio.Dtos;
using MyFinance.Application.Quotes;

namespace MyFinance.Api.Endpoints;

public static class QuoteEndpoints
{
    private const int MaxTickers = 20;

    public static void MapQuoteEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api").WithTags("Cotações");

        api.MapGet("/cotacoes", async (string? tickers, QuoteService service, CancellationToken ct) =>
        {
            var list = (tickers ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (list.Length == 0)
                return Results.Json(new ErrorResponse("Informe ao menos um ticker. Ex.: ?tickers=PETR4,AAPL"), statusCode: 400);
            if (list.Length > MaxTickers)
                return Results.Json(new ErrorResponse($"No máximo {MaxTickers} tickers por pedido."), statusCode: 400);
            return Results.Ok(await service.GetManyAsync(list, ct));
        })
        .WithSummary("Cotação atual de tickers")
        .WithDescription("""
Preço atual de até 20 tickers, separados por vírgula.

- **B3** (PETR4, MXRF11, IVVB11): brapi; se a cota acabar ou ela falhar, Yahoo Finance.
- **EUA** (AAPL, VOO) e **moedas** (USD, EUR): Yahoo Finance. Preços em dólar vêm convertidos em `precoEmReais`.
- Cada preço é reaproveitado por `Cotacoes.CacheMinutos` (configs.json).
- Se todas as fontes falharem, vem o último preço guardado com `desatualizada: true`.
- Tickers que nenhuma fonte conhece ficam fora da lista.

Precisa do token da brapi em `Cotacoes:BrapiToken` (user-secrets). Sem ele, tudo vem do Yahoo.
""")
        .Produces<List<Quote>>(StatusCodes.Status200OK)
        .Produces<ErrorResponse>(StatusCodes.Status400BadRequest);

        api.MapGet("/carteira", async (PortfolioService portfolio, CancellationToken ct) =>
            Results.Ok(await portfolio.BuildAsync(ct)))
        .WithSummary("Carteira com preço atual")
        .WithDescription("""
Os investimentos do banco já calculados, do maior para o menor valor atual.

- **Renda variável:** `atual = quantidade × preço em reais`; `rendimento` em % sobre o investido.
- **Renda fixa:** por enquanto, `atual` é o valor aplicado (`fonte: "valor aplicado"`).
- **Classe:** vem da brapi (ações, FIIs, ETFs, BDRs); fora da B3 é Internacional.
- Sem cotação, o ativo aparece pelo valor aplicado com `fonte: "sem cotação"` e `desatualizada: true`.
""")
        .Produces<List<PortfolioItem>>(StatusCodes.Status200OK);
    }
}
