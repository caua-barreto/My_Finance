// =====================================================================
// DEEP SEEK PROVIDER (cliente do DeepSeek)
//
// CAMADA:    Infrastructure (fala com o mundo de fora).
// USADO POR: todos que pedem IAiProvider
//
// Chama POST {BaseUrl}/chat/completions (formato compatível com a OpenAI).
// Usa HttpClient direto porque o DeepSeek tem o campo "thinking"
// (raciocínio ligado/desligado), que os SDKs da OpenAI não expõem.
//
// Configuração: configs.json (raiz do repositório) → seção "DeepSeek".
// A chave NÃO fica lá:
//   dotnet user-secrets set "DeepSeek:ApiKey" "<sua chave>"
// ou a variável de ambiente DeepSeek__ApiKey.
//
// PRIVACIDADE: os dados financeiros do usuário são enviados ao DeepSeek,
// cujos servidores ficam na China. Nada do conteúdo é registrado em log.
// =====================================================================

using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Options;

namespace MyFinance.Infrastructure.Ai;

public class DeepSeekProvider(
    HttpClient http,
    IOptionsMonitor<AiModelOptions> options,
    CallLimiter limit,
    ILogger<DeepSeekProvider> log) : IAiProvider
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.CurrentValue.ApiKey);

    public async Task<string> CompleteAsync(IReadOnlyList<AiMessage> messages, bool json, CancellationToken ct)
    {
        var response = await limit.RunAsync(() => Call(BuildBody(options.CurrentValue, messages, json), ct), ct);
        // No modo JSON, o DeepSeek pode devolver só espaços quando falha em gerar JSON.
        if (string.IsNullOrWhiteSpace(response.Text)) throw new EmptyAiResponseException();
        return response.Text;
    }

    public async Task<ToolCompletion> CompleteWithToolsAsync(
        IReadOnlyList<AiMessage> messages, JsonArray tools, CancellationToken ct)
    {
        var body = BuildBody(options.CurrentValue, messages, json: false);
        body["tools"] = tools.DeepClone();
        body["tool_choice"] = "auto";
        var response = await limit.RunAsync(() => Call(body, ct), ct);
        if (response.ToolCalls.Count == 0 && string.IsNullOrWhiteSpace(response.Text)) throw new EmptyAiResponseException();
        return response;
    }

    /// <summary>Corpo do pedido, montado a partir da configuração atual.</summary>
    public static JsonObject BuildBody(AiModelOptions o, IReadOnlyList<AiMessage> messages, bool json)
    {
        var body = new JsonObject
        {
            ["model"] = o.Model,
            ["messages"] = new JsonArray(messages.Select(BuildMessage).ToArray()),
            ["max_tokens"] = o.MaxTokens,
            ["stream"] = false,
            ["thinking"] = new JsonObject { ["type"] = o.Think ? "enabled" : "disabled" },
        };
        if (o.Think) body["reasoning_effort"] = o.ReasoningEffort;
        else body["temperature"] = o.Temperature;
        if (json) body["response_format"] = new JsonObject { ["type"] = "json_object" };
        return body;
    }

    private static JsonNode BuildMessage(AiMessage m)
    {
        var node = new JsonObject { ["role"] = m.Role, ["content"] = m.Content };
        if (m.ToolCallId is not null) node["tool_call_id"] = m.ToolCallId;
        if (m.ToolCalls is { Count: > 0 })
            node["tool_calls"] = new JsonArray(m.ToolCalls.Select(c => (JsonNode)new JsonObject
            {
                ["id"] = c.Id,
                ["type"] = "function",
                ["function"] = new JsonObject { ["name"] = c.Name, ["arguments"] = c.Arguments },
            }).ToArray());
        return node;
    }

    private async Task<ToolCompletion> Call(JsonObject body, CancellationToken ct)
    {
        var o = options.CurrentValue;

        // Timeout por chamada (relido do configs.json a cada pedido).
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(o.TimeoutSeconds));

        using var request = new HttpRequestMessage(HttpMethod.Post, o.BaseUrl.TrimEnd('/') + "/chat/completions")
        {
            Content = new StringContent(body.ToJsonString(), System.Text.Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", o.ApiKey);

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, deadline.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new AiProviderException($"O DeepSeek não respondeu em {o.TimeoutSeconds} segundos.");
        }
        catch (HttpRequestException e)
        {
            throw new AiProviderException("Não foi possível falar com o DeepSeek.", e);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                // Só o código: o corpo do erro pode ecoar parte do pedido.
                log.LogWarning("DeepSeek respondeu {Status}", (int)response.StatusCode);
                var reason = (int)response.StatusCode switch
                {
                    400 => "O DeepSeek recusou o pedido. Confira o modelo e os parâmetros no configs.json.",
                    401 => "A chave do DeepSeek é inválida.",
                    402 => "A conta do DeepSeek está sem saldo.",
                    429 => "O DeepSeek está limitando os pedidos. Tente de novo em instantes.",
                    _ => "O DeepSeek não conseguiu responder agora.",
                };
                throw new AiProviderException(reason);
            }

            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(deadline.Token), cancellationToken: deadline.Token);
            return Parse(doc.RootElement);
        }
    }

    /// <summary>Lê choices[0].message: texto e, se houver, tool_calls.</summary>
    public static ToolCompletion Parse(JsonElement root)
    {
        var message = root.GetProperty("choices")[0].GetProperty("message");
        var text = message.TryGetProperty("content", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null;
        var calls = new List<ToolCall>();
        if (message.TryGetProperty("tool_calls", out var list) && list.ValueKind == JsonValueKind.Array)
            foreach (var call in list.EnumerateArray())
            {
                var function = call.GetProperty("function");
                calls.Add(new(
                    call.GetProperty("id").GetString() ?? "",
                    function.GetProperty("name").GetString() ?? "",
                    function.TryGetProperty("arguments", out var a) ? a.GetString() ?? "{}" : "{}"));
            }
        return new(text, calls);
    }
}
