// =====================================================================
// ROTAS DE COTAÇÕES
//
//   GET /api/cotacoes?tickers=PETR4,AAPL,USD  → preço atual de cada ticker
//   GET /api/carteira                         → investimentos do banco com o preço atual
// =====================================================================

using MyFinance.Api.Contracts;
using MyFinance.Application.Portfolio;
using MyFinance.Application.Portfolio.Dtos;
using MyFinance.Application.Quotes;

namespace MyFinance.Api.Endpoints;

public static class CotacoesEndpoints
{
    private const int MaximoDeTickers = 20;

    public static void MapCotacoesEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api").WithTags("Cotações");

        api.MapGet("/cotacoes", async (string? tickers, ServicoDeCotacoes servico, CancellationToken ct) =>
        {
            var lista = (tickers ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (lista.Length == 0)
                return Results.Json(new ErroDaApi("Informe ao menos um ticker. Ex.: ?tickers=PETR4,AAPL"), statusCode: 400);
            if (lista.Length > MaximoDeTickers)
                return Results.Json(new ErroDaApi($"No máximo {MaximoDeTickers} tickers por pedido."), statusCode: 400);
            return Results.Ok(await servico.BuscarVariasAsync(lista, ct));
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
        .Produces<List<Cotacao>>(StatusCodes.Status200OK)
        .Produces<ErroDaApi>(StatusCodes.Status400BadRequest);

        api.MapGet("/carteira", async (ServicoDeCarteira carteira, CancellationToken ct) =>
            Results.Ok(await carteira.MontarAsync(ct)))
        .WithSummary("Carteira com preço atual")
        .WithDescription("""
Os investimentos do banco já calculados, do maior para o menor valor atual.

- **Renda variável:** `atual = quantidade × preço em reais`; `rendimento` em % sobre o investido.
- **Renda fixa:** por enquanto, `atual` é o valor aplicado (`fonte: "valor aplicado"`).
- **Classe:** vem da brapi (ações, FIIs, ETFs, BDRs); fora da B3 é Internacional.
- Sem cotação, o ativo aparece pelo valor aplicado com `fonte: "sem cotação"` e `desatualizada: true`.
""")
        .Produces<List<ItemDaCarteira>>(StatusCodes.Status200OK);
    }
}
