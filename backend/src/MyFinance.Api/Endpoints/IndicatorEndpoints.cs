// =====================================================================
// ROTA DE INDICADORES ECONÔMICOS
//
//   GET /api/indicadores   dólar, Selic, IPCA e IGP-M
//     200 → ao menos um valor · 503 → nenhuma fonte respondeu
//
// CAMADA: Api. A busca fica atrás de IEconomicIndicators.
// =====================================================================

using MyFinance.Api.Contracts;
using MyFinance.Application.Indicators;
using MyFinance.Application.Indicators.Dtos;

namespace MyFinance.Api.Endpoints;

public static class IndicatorEndpoints
{
    public static void MapIndicatorEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/indicadores", async (IEconomicIndicators indicators, CancellationToken ct) =>
        {
            var r = await indicators.GetAsync(ct);
            return r is { Dollar: null, Selic: null, Ipca: null, Igpm: null }
                ? Results.Json(new ErrorResponse("Nenhuma fonte de indicadores respondeu. Tente de novo em alguns minutos."), statusCode: 503)
                : Results.Ok(r);
        })
        .WithTags("Indicadores")
        .WithSummary("Indicadores econômicos")
        .WithDescription("""
Busca, ao mesmo tempo, quatro indicadores em APIs públicas:

| Campo | Fonte |
|---|---|
| `dolar` | AwesomeAPI (USD-BRL, compra) |
| `selic` | Banco Central, SGS 432 (meta, % ao ano) |
| `ipca` | Banco Central, SGS 13522 (acumulado em 12 meses, %) |
| `igpm` | Banco Central, SGS 189 (os 12 últimos meses compostos: ∏(1 + r/100) − 1, em %) |

Cada valor fica **6 horas** em cache. As fontes são independentes: se uma falhar (limite de 10 s), as outras continuam e a que falhou
devolve o último valor válido, ou `null` se nunca respondeu. A rota só responde **503** quando nenhuma das quatro tem valor.
""")
        .Produces<IndicatorsResponse>(StatusCodes.Status200OK)
        .Produces<ErrorResponse>(StatusCodes.Status503ServiceUnavailable);
    }
}
