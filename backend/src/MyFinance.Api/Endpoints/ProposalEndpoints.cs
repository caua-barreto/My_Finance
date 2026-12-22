// =====================================================================
// ROTAS DE PROPOSTAS
//
//   POST /api/propostas/aplicar  { propostas: [...] }
//     200 → o que foi gravado · 400 → erros por item (nada foi gravado)
// É o único caminho pelo qual o chat e a importação mudam o banco.
// =====================================================================

using MyFinance.Application.Proposals;
using MyFinance.Application.Proposals.Dtos;

namespace MyFinance.Api.Endpoints;

public static class PropostasEndpoints
{
    public static void MapPropostasEndpoints(this WebApplication app)
    {
        app.MapPost("/api/propostas/aplicar", async (PedidoAplicar pedido, AplicadorDePropostas aplicador, CancellationToken ct) =>
        {
            var propostas = pedido.Propostas ?? [];
            var erros = await aplicador.ValidarAsync(propostas, ct);
            if (erros.Count > 0) return Results.BadRequest(new { erros });
            return Results.Ok(await aplicador.AplicarAsync(propostas, ct));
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
        .Produces<ResultadoAplicar>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest);
    }
}
