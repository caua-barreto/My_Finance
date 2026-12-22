// =====================================================================
// RESULTADO DO SERVIÇO → RESPOSTA HTTP
//
//   Success  → o que a rota decidir (200 ou 201)
//   NotFound → 404
//   Invalid  → 400, com a mensagem pronta para a tela
//
// Fica num lugar só para toda rota responder do mesmo jeito.
// =====================================================================

using MyFinance.Application.Common;

namespace MyFinance.Api.Endpoints;

internal static class OperationResultExtensions
{
    public static IResult ToHttpResult<T>(this OperationResult<T> result, Func<T, IResult> onSuccess) => result.Status switch
    {
        OperationStatus.NotFound => Results.NotFound(),
        OperationStatus.Invalid => Results.BadRequest(result.Error),
        _ => onSuccess(result.Value!),
    };
}
