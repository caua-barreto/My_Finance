// =====================================================================
// PROVEDOR DE IA (a costura que permite trocar de modelo)
//
// O resto do backend só conhece esta interface. Hoje a implementação é o
// DeepSeek; um ClaudeProvedor, por exemplo, entraria aqui sem mudar mais nada.
// =====================================================================

namespace MyFinance.API.Ia.Provedores;

/// <summary>
/// Uma mensagem para o modelo. Papel: "system", "user", "assistant" ou "tool".
/// Chamadas: ferramentas que o assistente pediu. IdDaChamada: a qual chamada um "tool" responde.
/// </summary>
public record MensagemIA(string Papel, string Conteudo, IReadOnlyList<ChamadaDeFerramenta>? Chamadas = null, string? IdDaChamada = null);

/// <summary>Uma ferramenta pedida pelo modelo. Argumentos: JSON em texto, ainda não conferido.</summary>
public record ChamadaDeFerramenta(string Id, string Nome, string Argumentos);

/// <summary>Resposta de uma rodada com ferramentas: texto final OU chamadas a executar.</summary>
public record RespostaComFerramentas(string? Texto, IReadOnlyList<ChamadaDeFerramenta> Chamadas);

public interface IProvedorIA
{
    /// <summary>false quando falta a chave de API.</summary>
    bool Configurado { get; }

    /// <summary>Devolve o texto da resposta. Com json = true, pede um objeto JSON.</summary>
    Task<string> CompletarAsync(IReadOnlyList<MensagemIA> mensagens, bool json, CancellationToken ct);

    /// <summary>
    /// Uma rodada com ferramentas (formato "tools" da OpenAI). O provedor só DEVOLVE as chamadas;
    /// quem executa é o AgenteDoChat. Padrão: provedor sem ferramentas responde só com texto.
    /// </summary>
    async Task<RespostaComFerramentas> CompletarComFerramentasAsync(
        IReadOnlyList<MensagemIA> mensagens, System.Text.Json.Nodes.JsonArray ferramentas, CancellationToken ct) =>
        new(await CompletarAsync(mensagens.Where(m => m.Papel != "tool" && m.Chamadas is null).ToList(), json: false, ct), []);
}

/// <summary>Falha ao falar com o provedor (rede, chave inválida, limite, resposta vazia).</summary>
public class FalhaDoProvedorException(string mensagem, Exception? causa = null) : Exception(mensagem, causa);

/// <summary>O provedor respondeu, mas sem conteúdo (no modo JSON, sinal de que não conseguiu gerar JSON).</summary>
public class RespostaVaziaException() : FalhaDoProvedorException("A IA devolveu uma resposta vazia.");
