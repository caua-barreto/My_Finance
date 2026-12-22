// =====================================================================
// SCRIPTED AI PROVIDER (IA falsa que segue um roteiro de respostas)
// =====================================================================

using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Ai;

namespace MyFinance.Tests.Support;

/// <summary>Responde em sequência; cada item é texto ou uma lista de chamadas de ferramenta.</summary>
public class ScriptedAiProvider(params object[] script) : IAiProvider
{
    private int _step;
    public List<IReadOnlyList<AiMessage>> Received { get; } = [];
    public int ToolRounds { get; private set; }
    public bool IsConfigured => true;

    public Task<string> CompleteAsync(IReadOnlyList<AiMessage> messages, bool json, CancellationToken ct)
    {
        Received.Add(messages.ToList());
        return Task.FromResult(script[Math.Min(_step++, script.Length - 1)] as string ?? "texto final");
    }

    public Task<ToolCompletion> CompleteWithToolsAsync(IReadOnlyList<AiMessage> messages, JsonArray tools, CancellationToken ct)
    {
        Received.Add(messages.ToList());
        ToolRounds++;
        var item = script[Math.Min(_step++, script.Length - 1)];
        return Task.FromResult(item is ToolCall[] calls
            ? new ToolCompletion("", calls)
            : new ToolCompletion((string)item, []));
    }
}
