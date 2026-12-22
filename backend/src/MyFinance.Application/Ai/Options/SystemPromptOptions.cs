using Microsoft.Extensions.Options;
using MyFinance.Application.Ai.Prompts;
using MyFinance.Application.Common;

namespace MyFinance.Application.Ai.Options;

public class SystemPromptOpcoes
{
    public const string Secao = "SystemPrompt";

    public List<string> Regras { get; set; } = [];
    public Dictionary<string, List<string>> Secoes { get; set; } = [];
    public List<string> FormatoAnalise { get; set; } = [];
    public List<string> FormatoConversa { get; set; } = [];
    public string AberturaDaConversa { get; set; } = "Entendi os dados. Pode perguntar.";
    public string CabecalhoDosFatos { get; set; } = "FOLHA DE FATOS (dados da pessoa, já calculados):";
    /// <summary>Título do bloco com os destaques das 4 áreas, enviado ao Resumo.</summary>
    public string CabecalhoDasAreas { get; set; } = "";
    /// <summary>Regras extras do chat quando ele pode usar ferramentas (buscar e propor mudanças).</summary>
    public List<string> FerramentasDoChat { get; set; } = [];
    /// <summary>Prompt que transforma o texto de um extrato (PDF ou OCR) em lançamentos JSON.</summary>
    public List<string> ExtracaoDeExtrato { get; set; } = [];
    /// <summary>Prompt que descobre quais colunas de uma planilha são data, valor e descrição.</summary>
    public List<string> MapeamentoDeColunas { get; set; } = [];

    /// <summary>Junta as linhas de um texto do arquivo.</summary>
    public static string Juntar(IEnumerable<string>? linhas) => string.Join("\n", linhas ?? []).Trim();
}

public class ValidarSystemPrompt : IValidateOptions<SystemPromptOpcoes>
{
    public ValidateOptionsResult Validate(string? name, SystemPromptOpcoes o)
    {
        var erros = new List<string>();
        if (SystemPromptOpcoes.Juntar(o.Regras).Length == 0) erros.Add("SystemPrompt.Regras está vazio.");
        foreach (var secao in Especialistas.Secoes)
            if (!o.Secoes.TryGetValue(secao, out var linhas) || SystemPromptOpcoes.Juntar(linhas).Length == 0)
                erros.Add($"SystemPrompt.Secoes.{secao} está faltando ou vazio.");
        var formato = SystemPromptOpcoes.Juntar(o.FormatoAnalise);
        if (formato.Length == 0) erros.Add("SystemPrompt.FormatoAnalise está vazio.");
        else if (!formato.Contains("json", StringComparison.OrdinalIgnoreCase))
            erros.Add("SystemPrompt.FormatoAnalise precisa conter a palavra 'json' (exigência do DeepSeek).");
        if (SystemPromptOpcoes.Juntar(o.FormatoConversa).Length == 0) erros.Add("SystemPrompt.FormatoConversa está vazio.");
        if (string.IsNullOrWhiteSpace(o.CabecalhoDasAreas)) erros.Add("SystemPrompt.CabecalhoDasAreas está vazio.");
        if (SystemPromptOpcoes.Juntar(o.FerramentasDoChat).Length == 0) erros.Add("SystemPrompt.FerramentasDoChat está vazio.");
        foreach (var (nome, linhas) in new[] { ("ExtracaoDeExtrato", o.ExtracaoDeExtrato), ("MapeamentoDeColunas", o.MapeamentoDeColunas) })
        {
            var texto = SystemPromptOpcoes.Juntar(linhas);
            if (texto.Length == 0) erros.Add($"SystemPrompt.{nome} está vazio.");
            else if (!texto.Contains("json", StringComparison.OrdinalIgnoreCase))
                erros.Add($"SystemPrompt.{nome} precisa conter a palavra 'json' (exigência do DeepSeek).");
        }
        return ValidacaoDeOpcoes.Resultado(erros, "system_prompt.json");
    }
}
