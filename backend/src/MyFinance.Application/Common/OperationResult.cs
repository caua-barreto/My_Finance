// =====================================================================
// RESULTADO DE UMA OPERAÇÃO
//
// Os serviços dizem O QUE aconteceu sem conhecer HTTP; a camada Api
// decide qual código responder (404, 400, 200...).
// =====================================================================

namespace MyFinance.Application.Common;

public enum OperationStatus
{
    Success,
    NotFound,
    Invalid,
}

public record OperationResult<T>(OperationStatus Status, T? Value = default, string? Error = null)
{
    public static OperationResult<T> Success(T value) => new(OperationStatus.Success, value);
    public static OperationResult<T> NotFound() => new(OperationStatus.NotFound);
    public static OperationResult<T> Invalid(string error) => new(OperationStatus.Invalid, Error: error);
}
