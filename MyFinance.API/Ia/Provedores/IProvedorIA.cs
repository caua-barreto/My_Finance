// =====================================================================
// PROVEDOR DE IA (a costura que permite trocar de modelo)
//
// O resto do backend só conhece esta interface. Hoje a implementação é o
// DeepSeek; um ClaudeProvedor, por exemplo, entraria aqui sem mudar mais nada.
// =====================================================================

namespace MyFinance.API.Ia.Provedores;

/// <summary>Uma mensagem para o modelo. Papel: "system", "user" ou "assistant".</summary>
public record MensagemIA(string Papel, string Conteudo);

public interface IProvedorIA
{
    /// <summary>false quando falta a chave de API.</summary>
    bool Configurado { get; }

    /// <summary>Devolve o texto da resposta. Com json = true, pede um objeto JSON.</summary>
    Task<string> CompletarAsync(IReadOnlyList<MensagemIA> mensagens, bool json, CancellationToken ct);
}

/// <summary>Falha ao falar com o provedor (rede, chave inválida, limite, resposta vazia).</summary>
public class FalhaDoProvedorException(string mensagem, Exception? causa = null) : Exception(mensagem, causa);

/// <summary>O provedor respondeu, mas sem conteúdo (no modo JSON, sinal de que não conseguiu gerar JSON).</summary>
public class RespostaVaziaException() : FalhaDoProvedorException("A IA devolveu uma resposta vazia.");
