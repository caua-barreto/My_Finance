// =====================================================================
// CHAT AGENT (agente do chat)
//
// O QUE FAZ: conversa com a pessoa, consulta o banco e PROPÕE mudanças.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: AiEndpoints (POST /api/ia/conversa)
//
// FLUXO:
//   pergunta ─► modelo ─┬─► texto final ─────────────────────────► resposta
//                       └─► ferramentas ─► C# executa ─► modelo (até 4 rodadas)
//
// As ferramentas ficam em dois arquivos vizinhos:
//   ChatToolDefinitions = o que o modelo pode pedir
//   ChatToolExecutor    = o que o C# faz com cada pedido
// =====================================================================

using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Options;
using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Facts;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.Ai.Prompts;
using MyFinance.Application.Proposals.Dtos;

namespace MyFinance.Application.Ai.Chat;

public record ChatAgentReply(string Text, List<Proposal> Proposals);

public class ChatAgent(
    ChatToolExecutor tools,
    IAiProvider provider,
    SpecialistPrompts prompts,
    IOptionsMonitor<SystemPromptOptions> texts,
    IOptionsMonitor<ChatOptions> chatOptions,
    TimeProvider clock,
    ILogger<ChatAgent> log)
{
    public const int MaxRounds = 4;

    /// <summary>Limite de caracteres da pergunta (configs.json → Conversa).</summary>
    public int MaxQuestionLength => chatOptions.CurrentValue.MaxQuestionLength;

    public async Task<ChatAgentReply> ReplyAsync(
        string section, FinancialContext context, IEnumerable<ChatMessage> history, string question, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var messages = new List<AiMessage>
        {
            new("system",
                $"{prompts.ChatSystemPrompt(section, today)}\n\n{SystemPromptOptions.JoinLines(texts.CurrentValue.ChatTools)}\n\n" +
                $"HOJE: {today:yyyy-MM-dd} ({today.ToString("dddd", new CultureInfo("pt-BR"))})"),
            new("user", prompts.FactsMessage(FactSheetBuilder.Build(context))),
            new("assistant", prompts.ChatOpening),
        };
        foreach (var m in history.TakeLast(chatOptions.CurrentValue.HistoryMessages))
            if (!string.IsNullOrWhiteSpace(m.Text))
                messages.Add(new(m.Author == "ia" ? "assistant" : "user", m.Text));
        messages.Add(new("user", question.Trim()));

        var proposals = new List<Proposal>();
        var stopwatch = Stopwatch.StartNew();
        for (var round = 1; ; round++)
        {
            // Última rodada sem ferramentas: o modelo é obrigado a responder em texto.
            if (round == MaxRounds)
            {
                var final = await provider.CompleteAsync(WithoutTools(messages), json: false, ct);
                return Finish(final, proposals, section, round, stopwatch);
            }

            var response = await provider.CompleteWithToolsAsync(messages, ChatToolDefinitions.Tools, ct);
            if (response.ToolCalls.Count == 0)
                return Finish(response.Text ?? "", proposals, section, round, stopwatch);

            messages.Add(new("assistant", response.Text ?? "", response.ToolCalls));
            foreach (var call in response.ToolCalls)
                messages.Add(new("tool", await tools.ExecuteAsync(call, proposals, today, ct), ToolCallId: call.Id));
        }
    }

    private ChatAgentReply Finish(string text, List<Proposal> proposals, string section, int rounds, Stopwatch stopwatch)
    {
        log.LogInformation("Conversa em {Secao}: {Rodadas} rodada(s), {Propostas} proposta(s), {Ms} ms",
            section, rounds, proposals.Count, stopwatch.ElapsedMilliseconds);
        var clean = AnalysisValidator.CleanText(text);
        if (string.IsNullOrWhiteSpace(clean))
            clean = proposals.Count > 0 ? "Preparei as mudanças abaixo. Confira e confirme." : "Não consegui responder agora.";
        return new(clean, proposals);
    }

    /// <summary>Histórico sem as trocas de ferramenta, resumidas em texto (para a rodada final).</summary>
    private static List<AiMessage> WithoutTools(List<AiMessage> messages) =>
        messages.Select(m => m.Role == "tool" ? new AiMessage("user", $"[resultado da ferramenta] {m.Content}")
                            : m.ToolCalls is not null ? new AiMessage("assistant", string.IsNullOrWhiteSpace(m.Content) ? "(consultando os dados)" : m.Content)
                            : m).ToList();
}
