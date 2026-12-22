// =====================================================================
// PROVEDOR DEEPSEEK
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

public class DeepSeekProvedor(
    HttpClient http,
    IOptionsMonitor<DeepSeekOpcoes> opcoes,
    LimiteDeChamadas limite,
    ILogger<DeepSeekProvedor> log) : IProvedorIA
{
    public bool Configurado => !string.IsNullOrWhiteSpace(opcoes.CurrentValue.ApiKey);

    public async Task<string> CompletarAsync(IReadOnlyList<MensagemIA> mensagens, bool json, CancellationToken ct)
    {
        var resposta = await limite.Executar(() => Chamar(MontarCorpo(opcoes.CurrentValue, mensagens, json), ct), ct);
        // No modo JSON, o DeepSeek pode devolver só espaços quando falha em gerar JSON.
        if (string.IsNullOrWhiteSpace(resposta.Texto)) throw new RespostaVaziaException();
        return resposta.Texto;
    }

    public async Task<RespostaComFerramentas> CompletarComFerramentasAsync(
        IReadOnlyList<MensagemIA> mensagens, JsonArray ferramentas, CancellationToken ct)
    {
        var corpo = MontarCorpo(opcoes.CurrentValue, mensagens, json: false);
        corpo["tools"] = ferramentas.DeepClone();
        corpo["tool_choice"] = "auto";
        var resposta = await limite.Executar(() => Chamar(corpo, ct), ct);
        if (resposta.Chamadas.Count == 0 && string.IsNullOrWhiteSpace(resposta.Texto)) throw new RespostaVaziaException();
        return resposta;
    }

    /// <summary>Corpo do pedido, montado a partir da configuração atual.</summary>
    public static JsonObject MontarCorpo(DeepSeekOpcoes o, IReadOnlyList<MensagemIA> mensagens, bool json)
    {
        var corpo = new JsonObject
        {
            ["model"] = o.Modelo,
            ["messages"] = new JsonArray(mensagens.Select(Mensagem).ToArray()),
            ["max_tokens"] = o.MaxTokens,
            ["stream"] = false,
            ["thinking"] = new JsonObject { ["type"] = o.Pensar ? "enabled" : "disabled" },
        };
        if (o.Pensar) corpo["reasoning_effort"] = o.EsforcoRaciocinio;
        else corpo["temperature"] = o.Temperatura;
        if (json) corpo["response_format"] = new JsonObject { ["type"] = "json_object" };
        return corpo;
    }

    private static JsonNode Mensagem(MensagemIA m)
    {
        var no = new JsonObject { ["role"] = m.Papel, ["content"] = m.Conteudo };
        if (m.IdDaChamada is not null) no["tool_call_id"] = m.IdDaChamada;
        if (m.Chamadas is { Count: > 0 })
            no["tool_calls"] = new JsonArray(m.Chamadas.Select(c => (JsonNode)new JsonObject
            {
                ["id"] = c.Id,
                ["type"] = "function",
                ["function"] = new JsonObject { ["name"] = c.Nome, ["arguments"] = c.Argumentos },
            }).ToArray());
        return no;
    }

    private async Task<RespostaComFerramentas> Chamar(JsonObject corpo, CancellationToken ct)
    {
        var o = opcoes.CurrentValue;

        // Timeout por chamada (relido do configs.json a cada pedido).
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
        prazo.CancelAfter(TimeSpan.FromSeconds(o.TimeoutSegundos));

        using var pedido = new HttpRequestMessage(HttpMethod.Post, o.BaseUrl.TrimEnd('/') + "/chat/completions")
        {
            Content = new StringContent(corpo.ToJsonString(), System.Text.Encoding.UTF8, "application/json"),
        };
        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", o.ApiKey);

        HttpResponseMessage resposta;
        try
        {
            resposta = await http.SendAsync(pedido, prazo.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new FalhaDoProvedorException($"O DeepSeek não respondeu em {o.TimeoutSegundos} segundos.");
        }
        catch (HttpRequestException e)
        {
            throw new FalhaDoProvedorException("Não foi possível falar com o DeepSeek.", e);
        }

        using (resposta)
        {
            if (!resposta.IsSuccessStatusCode)
            {
                // Só o código: o corpo do erro pode ecoar parte do pedido.
                log.LogWarning("DeepSeek respondeu {Status}", (int)resposta.StatusCode);
                var motivo = (int)resposta.StatusCode switch
                {
                    400 => "O DeepSeek recusou o pedido. Confira o modelo e os parâmetros no configs.json.",
                    401 => "A chave do DeepSeek é inválida.",
                    402 => "A conta do DeepSeek está sem saldo.",
                    429 => "O DeepSeek está limitando os pedidos. Tente de novo em instantes.",
                    _ => "O DeepSeek não conseguiu responder agora.",
                };
                throw new FalhaDoProvedorException(motivo);
            }

            using var doc = await JsonDocument.ParseAsync(await resposta.Content.ReadAsStreamAsync(prazo.Token), cancellationToken: prazo.Token);
            return Ler(doc.RootElement);
        }
    }

    /// <summary>Lê choices[0].message: texto e, se houver, tool_calls.</summary>
    public static RespostaComFerramentas Ler(JsonElement raiz)
    {
        var mensagem = raiz.GetProperty("choices")[0].GetProperty("message");
        var texto = mensagem.TryGetProperty("content", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null;
        var chamadas = new List<ChamadaDeFerramenta>();
        if (mensagem.TryGetProperty("tool_calls", out var lista) && lista.ValueKind == JsonValueKind.Array)
            foreach (var chamada in lista.EnumerateArray())
            {
                var funcao = chamada.GetProperty("function");
                chamadas.Add(new(
                    chamada.GetProperty("id").GetString() ?? "",
                    funcao.GetProperty("name").GetString() ?? "",
                    funcao.TryGetProperty("arguments", out var a) ? a.GetString() ?? "{}" : "{}"));
            }
        return new(texto, chamadas);
    }
}
