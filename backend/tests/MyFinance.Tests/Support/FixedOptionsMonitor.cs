// =====================================================================
// FIXED OPTIONS MONITOR (IOptionsMonitor com valor trocável)
// =====================================================================

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace MyFinance.Tests.Support;

/// <summary>IOptionsMonitor com valor trocável, para os testes.</summary>
public class FixedOptionsMonitor<T>(T amount) : IOptionsMonitor<T>
{
    public T CurrentValue { get; set; } = amount;
    public T Get(string? name) => CurrentValue;
    public IDisposable? OnChange(Action<T, string?> listener) => null;
}
