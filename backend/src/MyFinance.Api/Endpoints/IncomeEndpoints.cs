// =====================================================================
// ROTAS DE PERFIL E RENDA
//
//   GET  /api/income   primeira renda cadastrada (ou nada)
//   POST /api/income   cadastra renda e objetivos
//
// CAMADA: Api. A gravação fica em IncomeService.
// =====================================================================

using MyFinance.Application.Incomes;
using MyFinance.Application.Incomes.Dtos;

namespace MyFinance.Api.Endpoints;

public static class IncomeEndpoints
{
    public static void MapIncomeEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/income", async (IncomeService service) =>
            Results.Ok(await service.GetFirstAsync()))
        .WithTags("Perfil e renda")
        .WithSummary("Ver renda cadastrada")
        .WithDescription("""
Devolve a primeira renda cadastrada, ou nada se ainda não houver.
""")
        .Produces<IncomeResponse>(StatusCodes.Status200OK);

        api.MapPost("/income", async (CreateIncomeRequest income, IncomeService service) =>
        {
            var created = await service.CreateAsync(income);
            return Results.Created($"/api/income/{created.Id}", created);
        })
        .WithTags("Perfil e renda")
        .WithSummary("Cadastrar renda")
        .WithDescription("""
Cadastra a renda mensal e uma descrição livre dos objetivos.
""")
        .Produces<IncomeResponse>(StatusCodes.Status201Created);
    }
}
