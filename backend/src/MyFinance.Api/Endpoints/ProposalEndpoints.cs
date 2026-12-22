// =====================================================================
// PROPOSAL ENDPOINTS (rotas de propostas)
//
// CAMADA:    Api (entrada HTTP: recebe, chama o serviço e responde).
//
//   POST /api/propostas/aplicar  { propostas: [...] }
//     200 → o que foi gravado · 400 → erros por item (nada foi gravado)
// É o único caminho pelo qual o chat e a importação mudam o banco.
// =====================================================================

using MyFinance.Application.Proposals;
using MyFinance.Application.Proposals.Dtos;

namespace MyFinance.Api.Endpoints;

public static class ProposalEndpoints
{
    public static void MapProposalEndpoints(this WebApplication app)
    {
        app.MapPost("/api/propostas/aplicar", async (ApplyProposalsRequest request, ProposalApplier applier, CancellationToken ct) =>
        {
            var proposals = request.Proposals ?? [];
            var errors = await applier.ValidateAsync(proposals, ct);
            if (errors.Count > 0) return Results.BadRequest(new { erros = errors });
            return Results.Ok(await applier.ApplyAsync(proposals, ct));
        })
        .WithTags("Propostas")
        .WithSummary("Aplicar propostas confirmadas")
        .WithDescription("""
Grava as propostas que o usuário confirmou na tela (vindas do chat ou da importação de extrato).

- Valida tudo antes. Se uma proposta tiver erro, **nada** é gravado e a resposta traz `erros` com o índice de cada uma.
- Se todas passarem, grava tudo numa única transação do banco.
- Até 200 propostas por pedido.

Atenção: grava de verdade no `myfinance.db`.
""")
        .Produces<ApplyProposalsResult>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest);
    }
}
