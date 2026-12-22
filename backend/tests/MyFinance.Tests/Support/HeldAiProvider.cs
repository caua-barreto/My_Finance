// =====================================================================
// HELD AI PROVIDER (IA falsa que só responde quando o teste libera)
// =====================================================================

using Microsoft.Extensions.Configuration;
using MyFinance.Application.Ai;

namespace MyFinance.Tests.Support;

/// <summary>Provedor que só responde quando o teste libera.</summary>
public class HeldAiProvider : IAiProvider
{
    private int _calls;
    public readonly TaskCompletionSource<string> Response = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Calls => _calls;
    public bool IsConfigured => true;

    public Task<string> CompleteAsync(IReadOnlyList<AiMessage> messages, bool json, CancellationToken ct)
    {
        Interlocked.Increment(ref _calls);
        return Response.Task;
    }
}
