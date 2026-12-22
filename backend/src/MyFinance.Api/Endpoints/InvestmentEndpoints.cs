// =====================================================================
// ROTAS DE INVESTIMENTOS (renda variável e renda fixa)
//
//   GET    /api/investments               lista tudo
//   POST   /api/investments/equity        cria renda variável
//   POST   /api/investments/fixed-income  cria renda fixa
//   PUT    /api/investments/{id}          corrige só os campos enviados
//   DELETE /api/investments/{id}          exclui
//
// CAMADA: Api. Só traduz HTTP; as regras ficam em InvestmentService.
// =====================================================================

using MyFinance.Application.Investments;
using MyFinance.Application.Investments.Dtos;

namespace MyFinance.Api.Endpoints;

public static class InvestmentEndpoints
{
    public static void MapInvestmentEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/investments", async (InvestmentService service) =>
            Results.Ok(await service.ListAsync()))
        .WithTags("Investimentos")
        .WithSummary("Listar investimentos")
        .WithDescription("""
Devolve renda variável e renda fixa juntas. O campo `type` diz qual é cada uma.

Ainda não há preço atual: só quantidade e preço médio de compra.
""")
        .Produces<List<InvestmentResponse>>(StatusCodes.Status200OK);

        api.MapPost("/investments/equity", async (CreateEquityRequest req, InvestmentService service) =>
            (await service.CreateEquityAsync(req)).ToHttpResult(i => Results.Created($"/api/investments/{i.Id}", i)))
        .WithTags("Investimentos")
        .WithSummary("Criar investimento de renda variável")
        .WithDescription("""
Ações, FIIs, ETFs. O `ticker` é obrigatório e é gravado em maiúsculas (`petr4` → `PETR4`).
""")
        .Produces<EquityResponse>(StatusCodes.Status201Created)
        .Produces<string>(StatusCodes.Status400BadRequest);

        api.MapPost("/investments/fixed-income", async (CreateFixedIncomeRequest req, InvestmentService service) =>
            (await service.CreateFixedIncomeAsync(req)).ToHttpResult(i => Results.Created($"/api/investments/{i.Id}", i)))
        .WithTags("Investimentos")
        .WithSummary("Criar investimento de renda fixa")
        .WithDescription("""
CDB, Tesouro, LCI etc. O `ticker` é obrigatório.

- `prefixRate`: taxa prefixada (% ao ano), se houver
- `posfixRate`: % do indexador (ex.: 110 para 110% do CDI), se houver
- `lastDate`: data de vencimento do título
""")
        .Produces<FixedIncomeResponse>(StatusCodes.Status201Created)
        .Produces<string>(StatusCodes.Status400BadRequest);

        api.MapPut("/investments/{id:int}", async (int id, UpdateInvestmentRequest req, InvestmentService service) =>
            (await service.UpdateAsync(id, req)).ToHttpResult(i => Results.Ok(i)))
        .WithTags("Investimentos")
        .WithSummary("Corrigir investimento")
        .WithDescription("Altera só os campos enviados (`quantity`, `averagePrice`, `date`, `ticker`).")
        .Produces<InvestmentResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);

        api.MapDelete("/investments/{id:int}", async (int id, InvestmentService service) =>
            await service.DeleteAsync(id) ? Results.NoContent() : Results.NotFound())
        .WithTags("Investimentos")
        .WithSummary("Excluir investimento")
        .WithDescription("Apaga o investimento. Não tem volta.")
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status404NotFound);
    }
}
