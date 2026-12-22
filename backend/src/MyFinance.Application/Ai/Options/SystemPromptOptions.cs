// =====================================================================
// SYSTEM PROMPT OPTIONS (texto dos prompts)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: SpecialistPrompts, ChatAgent, AiStatementExtractor
//
// Seção "SystemPrompt" do system_prompt.json (raiz do repositório).
// Cada texto é uma lista de linhas, para ficar legível no arquivo.
// =====================================================================

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MyFinance.Application.Ai.Prompts;
using MyFinance.Application.Common;

namespace MyFinance.Application.Ai.Options;

public class SystemPromptOptions
{
    public const string SectionName = "SystemPrompt";

    [ConfigurationKeyName("Regras")]
    public List<string> Rules { get; set; } = [];
    [ConfigurationKeyName("Secoes")]
    public Dictionary<string, List<string>> Sections { get; set; } = [];
    [ConfigurationKeyName("FormatoAnalise")]
    public List<string> AnalysisFormat { get; set; } = [];
    [ConfigurationKeyName("FormatoConversa")]
    public List<string> ChatFormat { get; set; } = [];
    [ConfigurationKeyName("AberturaDaConversa")]
    public string ChatOpening { get; set; } = "Entendi os dados. Pode perguntar.";
    [ConfigurationKeyName("CabecalhoDosFatos")]
    public string FactsHeader { get; set; } = "FOLHA DE FATOS (dados da pessoa, já calculados):";
    /// <summary>Título do bloco com os destaques das 4 áreas, enviado ao Resumo.</summary>
    [ConfigurationKeyName("CabecalhoDasAreas")]
    public string AreasHeader { get; set; } = "";
    /// <summary>Regras extras do chat quando ele pode usar ferramentas (buscar e propor mudanças).</summary>
    [ConfigurationKeyName("FerramentasDoChat")]
    public List<string> ChatTools { get; set; } = [];
    /// <summary>Prompt que transforma o texto de um extrato (PDF ou OCR) em lançamentos JSON.</summary>
    [ConfigurationKeyName("ExtracaoDeExtrato")]
    public List<string> StatementExtraction { get; set; } = [];
    /// <summary>Prompt que descobre quais colunas de uma planilha são data, valor e descrição.</summary>
    [ConfigurationKeyName("MapeamentoDeColunas")]
    public List<string> ColumnMapping { get; set; } = [];

    /// <summary>Junta as linhas de um texto do arquivo.</summary>
    public static string JoinLines(IEnumerable<string>? lines) => string.Join("\n", lines ?? []).Trim();
}

public class SystemPromptOptionsValidator : IValidateOptions<SystemPromptOptions>
{
    public ValidateOptionsResult Validate(string? name, SystemPromptOptions o)
    {
        var errors = new List<string>();
        if (SystemPromptOptions.JoinLines(o.Rules).Length == 0) errors.Add("SystemPrompt.Regras está vazio.");
        foreach (var section in SpecialistPrompts.Sections)
            if (!o.Sections.TryGetValue(section, out var lines) || SystemPromptOptions.JoinLines(lines).Length == 0)
                errors.Add($"SystemPrompt.Secoes.{section} está faltando ou vazio.");
        var format = SystemPromptOptions.JoinLines(o.AnalysisFormat);
        if (format.Length == 0) errors.Add("SystemPrompt.FormatoAnalise está vazio.");
        else if (!format.Contains("json", StringComparison.OrdinalIgnoreCase))
            errors.Add("SystemPrompt.FormatoAnalise precisa conter a palavra 'json' (exigência do DeepSeek).");
        if (SystemPromptOptions.JoinLines(o.ChatFormat).Length == 0) errors.Add("SystemPrompt.FormatoConversa está vazio.");
        if (string.IsNullOrWhiteSpace(o.AreasHeader)) errors.Add("SystemPrompt.CabecalhoDasAreas está vazio.");
        if (SystemPromptOptions.JoinLines(o.ChatTools).Length == 0) errors.Add("SystemPrompt.FerramentasDoChat está vazio.");
        foreach (var (promptName, lines) in new[] { ("ExtracaoDeExtrato", o.StatementExtraction), ("MapeamentoDeColunas", o.ColumnMapping) })
        {
            var text = SystemPromptOptions.JoinLines(lines);
            if (text.Length == 0) errors.Add($"SystemPrompt.{promptName} está vazio.");
            else if (!text.Contains("json", StringComparison.OrdinalIgnoreCase))
                errors.Add($"SystemPrompt.{promptName} precisa conter a palavra 'json' (exigência do DeepSeek).");
        }
        return OptionsValidation.Result(errors, "system_prompt.json");
    }
}
