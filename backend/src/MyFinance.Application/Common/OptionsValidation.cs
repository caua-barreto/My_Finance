using Microsoft.Extensions.Options;

namespace MyFinance.Application.Common;

internal static class ValidacaoDeOpcoes
{
    internal static ValidateOptionsResult Resultado(List<string> erros, string arquivo) =>
        erros.Count == 0 ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(erros.Select(e => $"[{arquivo}] {e}"));
}
