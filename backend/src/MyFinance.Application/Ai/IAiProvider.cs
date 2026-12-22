// =====================================================================
// I AI PROVIDER (contrato: o modelo de IA)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: FinancialAnalyst, ChatAgent, AiStatementExtractor.
//            Implementado por DeepSeekProvider
//
// O resto do backend só conhece esta interface. Para trocar de modelo, crie outra
// classe que a implemente e registre no DependencyInjection da Infrastructure.
// =====================================================================

namespace MyFinance.Application.Ai;

/// <summary>
/// Uma mensagem para o modelo. Role: "system", "user", "assistant" ou "tool".
/// ToolCalls: ferramentas que o assistente pediu. ToolCallId: a qual chamada um "tool" responde.
/// </summary>
public record AiMessage(string Role, string Content, IReadOnlyList<ToolCall>? ToolCalls = null, string? ToolCallId = null);

/// <summary>Uma ferramenta pedida pelo modelo. Arguments: JSON em texto, ainda não conferido.</summary>
public record ToolCall(string Id, string Name, string Arguments);

/// <summary>Resposta de uma rodada com ferramentas: texto final OU chamadas a executar.</summary>
public record ToolCompletion(string? Text, IReadOnlyList<ToolCall> ToolCalls);

public interface IAiProvider
{
    /// <summary>false quando falta a chave de API.</summary>
    bool IsConfigured { get; }

    /// <summary>Devolve o texto da resposta. Com json = true, pede um objeto JSON.</summary>
    Task<string> CompleteAsync(IReadOnlyList<AiMessage> messages, bool json, CancellationToken ct);

    /// <summary>
    /// Uma rodada com ferramentas (formato "tools" da OpenAI). O provedor só DEVOLVE as chamadas;
    /// quem executa é o ChatAgent. Padrão: provedor sem ferramentas responde só com texto.
    /// </summary>
    async Task<ToolCompletion> CompleteWithToolsAsync(
        IReadOnlyList<AiMessage> messages, System.Text.Json.Nodes.JsonArray tools, CancellationToken ct) =>
        new(await CompleteAsync(messages.Where(m => m.Role != "tool" && m.ToolCalls is null).ToList(), json: false, ct), []);
}

/// <summary>Falha ao falar com o provedor (rede, chave inválida, limite, resposta vazia).</summary>
public class AiProviderException(string message, Exception? cause = null) : Exception(message, cause);

/// <summary>O provedor respondeu, mas sem conteúdo (no modo JSON, sinal de que não conseguiu gerar JSON).</summary>
public class EmptyAiResponseException() : AiProviderException("A IA devolveu uma resposta vazia.");
