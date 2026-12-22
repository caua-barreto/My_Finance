using Microsoft.Extensions.Options;
using MyFinance.Application.Common;

namespace MyFinance.Application.Ai.Options;

public class ConversaOpcoes
{
    public const string Secao = "Conversa";

    public int MensagensDeHistorico { get; set; } = 12;
    public int TamanhoMaximoDaPergunta { get; set; } = 1000;
}

public class ValidarConversa : IValidateOptions<ConversaOpcoes>
{
    public ValidateOptionsResult Validate(string? name, ConversaOpcoes o)
    {
        var erros = new List<string>();
        if (o.MensagensDeHistorico < 0) erros.Add("Conversa.MensagensDeHistorico não pode ser negativo.");
        if (o.TamanhoMaximoDaPergunta <= 0) erros.Add("Conversa.TamanhoMaximoDaPergunta precisa ser maior que zero.");
        return ValidacaoDeOpcoes.Resultado(erros, "configs.json");
    }
}
