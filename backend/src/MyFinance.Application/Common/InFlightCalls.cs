// =====================================================================
// IN FLIGHT CALLS (chamadas em andamento)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: FinancialAnalyst (IA) e QuoteService (cotações)
//
// Evita pagar duas vezes pela mesma coisa: se dois pedidos iguais chegam
// enquanto o primeiro ainda espera, o segundo recebe a MESMA Task.
//
//   pedido A ─► começa a chamada ─┐
//   pedido B (igual) ─► espera ───┴─► os dois recebem o mesmo resultado
//
// Singleton: precisa ser visto por todas as requisições.
// A entrada sai do dicionário quando a Task termina; falhas não ficam
// guardadas, então o próximo pedido tenta de novo.
// =====================================================================

using System.Collections.Concurrent;

namespace MyFinance.Application.Common;

/// <summary>Deduplicação genérica: pedidos iguais ao mesmo tempo esperam a mesma Task.
/// Usada pela IA (FinancialAnalysis) e pelas cotações (Quote?).</summary>
public class InFlightCalls<T>
{
    private readonly ConcurrentDictionary<string, Lazy<Task<T>>> _running = new();

    /// <summary>Quantas chamadas estão rodando agora (útil em testes e diagnósticos).</summary>
    public int Count => _running.Count;

    public Task<T> GetOrStart(string key, Func<Task<T>> generate)
    {
        // Lazy com ExecutionAndPublication: mesmo que dois GetOrAdd criem um Lazy cada,
        // só o que entrar no dicionário é executado.
        var lazy = _running.GetOrAdd(key, _ => new Lazy<Task<T>>(
            () => RunAsync(key, generate), LazyThreadSafetyMode.ExecutionAndPublication));
        return lazy.Value;
    }

    private async Task<T> RunAsync(string key, Func<Task<T>> generate)
    {
        try
        {
            // Task.Run: a chamada não herda o contexto nem o tempo de quem pediu primeiro.
            return await Task.Run(generate);
        }
        finally
        {
            _running.TryRemove(key, out _);
        }
    }
}
