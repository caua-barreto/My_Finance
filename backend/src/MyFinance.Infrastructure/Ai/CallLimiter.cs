namespace MyFinance.Infrastructure.Ai;

/// <summary>Limita quantas chamadas ao modelo rodam ao mesmo tempo (DeepSeek.ChamadasSimultaneas).</summary>
public class LimiteDeChamadas(int maximo)
{
    private readonly SemaphoreSlim _vagas = new(maximo, maximo);

    public int Maximo { get; } = maximo;

    public async Task<T> Executar<T>(Func<Task<T>> acao, CancellationToken ct)
    {
        await _vagas.WaitAsync(ct);
        try
        {
            return await acao();
        }
        finally
        {
            _vagas.Release();
        }
    }
}
