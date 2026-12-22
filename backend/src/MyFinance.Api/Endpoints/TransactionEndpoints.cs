// =====================================================================
// ROTAS DE TRANSAÇÕES (receitas e despesas)
//
//   GET    /api/transactions        lista, da mais recente para a mais antiga
//   POST   /api/transactions        cria
//   PUT    /api/transactions/{id}   corrige (mesmo corpo do POST)
//   DELETE /api/transactions/{id}   exclui
//
// CAMADA: Api. Só traduz HTTP; as regras ficam em TransactionService.
// =====================================================================

using MyFinance.Application.Transactions;
using MyFinance.Application.Transactions.Dtos;

namespace MyFinance.Api.Endpoints;

public static class TransactionEndpoints
{
    public static void MapTransactionEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/transactions", async (TransactionService service) =>
            Results.Ok(await service.ListAsync()))
        .WithTags("Transações")
        .WithSummary("Listar transações")
        .WithDescription("""
Devolve todas as receitas e despesas, da mais recente para a mais antiga.

`type`: **1** = receita, **2** = despesa.
""")
        .Produces<List<TransactionResponse>>(StatusCodes.Status200OK);

        api.MapPost("/transactions", async (CreateTransactionRequest req, TransactionService service) =>
        {
            var created = await service.CreateAsync(req);
            return Results.Created($"/api/transactions/{created.Id}", created); // 201 = criado
        })
        .WithTags("Transações")
        .WithSummary("Criar transação")
        .WithDescription("""
Grava uma receita ou despesa no banco e devolve a transação com o `id` criado.

- `type`: **1** = receita, **2** = despesa
- `date`: data e hora no formato ISO, ex.: `2026-12-19T12:00:00`
- `category`: texto livre; é o que agrupa os gastos no gráfico e na análise da IA

Atenção: grava de verdade no `myfinance.db`.
""")
        .Produces<TransactionResponse>(StatusCodes.Status201Created);

        api.MapPut("/transactions/{id:int}", async (int id, CreateTransactionRequest req, TransactionService service) =>
            (await service.UpdateAsync(id, req)).ToHttpResult(t => Results.Ok(t)))
        .WithTags("Transações")
        .WithSummary("Corrigir transação")
        .WithDescription("Substitui os dados de uma transação. Mesmo corpo do POST. Atenção: grava de verdade no `myfinance.db`.")
        .Produces<TransactionResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);

        api.MapDelete("/transactions/{id:int}", async (int id, TransactionService service) =>
            await service.DeleteAsync(id) ? Results.NoContent() : Results.NotFound())
        .WithTags("Transações")
        .WithSummary("Excluir transação")
        .WithDescription("Apaga a transação. Não tem volta.")
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status404NotFound);
    }
}
