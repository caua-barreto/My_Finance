// =====================================================================
// CHAMADAS EM ANDAMENTO
//
// Evita pagar duas vezes pela mesma análise: se dois pedidos iguais
// chegam enquanto o primeiro ainda espera o modelo, o segundo recebe a
// MESMA Task em vez de chamar o modelo de novo.
//
// Singleton: precisa ser visto por todas as requisições.
// A entrada sai do dicionário quando a Task termina; falhas não ficam
// guardadas, então o próximo pedido tenta de novo.
// =====================================================================

using System.Collections.Concurrent;

namespace MyFinance.API.Ia;

public class ChamadasEmAndamento
{
    private readonly ConcurrentDictionary<string, Lazy<Task<Analise>>> _emCurso = new();

    /// <summary>Quantas gerações estão rodando agora (útil em testes e diagnósticos).</summary>
    public int Quantidade => _emCurso.Count;

    public Task<Analise> ObterOuIniciar(string chave, Func<Task<Analise>> gerar)
    {
        // Lazy com ExecutionAndPublication: mesmo que dois GetOrAdd criem um Lazy cada,
        // só o que entrar no dicionário é executado.
        var lazy = _emCurso.GetOrAdd(chave, _ => new Lazy<Task<Analise>>(
            () => Executar(chave, gerar), LazyThreadSafetyMode.ExecutionAndPublication));
        return lazy.Value;
    }

    private async Task<Analise> Executar(string chave, Func<Task<Analise>> gerar)
    {
        try
        {
            // Task.Run: a geração não herda o contexto nem o tempo de quem pediu primeiro.
            return await Task.Run(gerar);
        }
        finally
        {
            _emCurso.TryRemove(chave, out _);
        }
    }
}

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
