// =====================================================================
// OPTIONS VALIDATION (resultado da validação das configurações)
//
// O QUE FAZ: junta os erros de um arquivo de configuração numa resposta só.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: todos os *OptionsValidator
// =====================================================================

using Microsoft.Extensions.Options;

namespace MyFinance.Application.Common;

internal static class OptionsValidation
{
    internal static ValidateOptionsResult Result(List<string> errors, string file) =>
        errors.Count == 0 ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors.Select(e => $"[{file}] {e}"));
}
