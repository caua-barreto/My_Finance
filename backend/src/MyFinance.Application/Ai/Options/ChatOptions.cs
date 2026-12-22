// =====================================================================
// CHAT OPTIONS (configuração do chat)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: ChatAgent
//
// Seção "Conversa" do configs.json (raiz do repositório).
// =====================================================================

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MyFinance.Application.Common;

namespace MyFinance.Application.Ai.Options;

public class ChatOptions
{
    public const string SectionName = "Conversa";

    [ConfigurationKeyName("MensagensDeHistorico")]
    public int HistoryMessages { get; set; } = 12;
    [ConfigurationKeyName("TamanhoMaximoDaPergunta")]
    public int MaxQuestionLength { get; set; } = 1000;
}

public class ChatOptionsValidator : IValidateOptions<ChatOptions>
{
    public ValidateOptionsResult Validate(string? name, ChatOptions o)
    {
        var errors = new List<string>();
        if (o.HistoryMessages < 0) errors.Add("Conversa.MensagensDeHistorico não pode ser negativo.");
        if (o.MaxQuestionLength <= 0) errors.Add("Conversa.TamanhoMaximoDaPergunta precisa ser maior que zero.");
        return OptionsValidation.Result(errors, "configs.json");
    }
}
