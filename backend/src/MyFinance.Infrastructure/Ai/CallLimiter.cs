// =====================================================================
// CALL LIMITER (limite de chamadas ao modelo)
//
// O QUE FAZ: faz fila quando há chamadas demais ao mesmo tempo.
// CAMADA:    Infrastructure (fala com o mundo de fora).
// USADO POR: DeepSeekProvider
//
// O limite é DeepSeek.ChamadasSimultaneas, no configs.json.
// =====================================================================

namespace MyFinance.Infrastructure.Ai;

/// <summary>Limita quantas chamadas ao modelo rodam ao mesmo tempo (DeepSeek.ChamadasSimultaneas).</summary>
public class CallLimiter(int max)
{
    private readonly SemaphoreSlim _slots = new(max, max);

    public int Maximum { get; } = max;

    public async Task<T> RunAsync<T>(Func<Task<T>> acao, CancellationToken ct)
    {
        await _slots.WaitAsync(ct);
        try
        {
            return await acao();
        }
        finally
        {
            _slots.Release();
        }
    }
}
