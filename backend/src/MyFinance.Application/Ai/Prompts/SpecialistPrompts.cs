// =====================================================================
// SPECIALIST PROMPTS (especialistas: um prompt por aba)
//
// O QUE FAZ: monta o prompt: as mesmas regras gerais + o foco da seção.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: FinancialAnalyst, ChatAgent
//
// O texto vem do system_prompt.json; aqui só se junta as partes.
// A lista de seções fica no código porque define quais valores as rotas aceitam.
// =====================================================================

using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Options;

namespace MyFinance.Application.Ai.Prompts;

public class SpecialistPrompts(IOptionsMonitor<SystemPromptOptions> prompts)
{
    public static readonly IReadOnlySet<string> Sections =
        new HashSet<string> { "resumo", "receitas", "despesas", "metas", "investimentos" };

    private SystemPromptOptions Current => prompts.CurrentValue;

    public string AnalysisSystemPrompt(string section, DateOnly today) =>
        BuildSystemPrompt(section, today, Current.AnalysisFormat);

    public string ChatSystemPrompt(string section, DateOnly today) =>
        BuildSystemPrompt(section, today, Current.ChatFormat);

    public string FactsMessage(string factSheet) => $"{Current.FactsHeader}\n\n{factSheet}";

    public string ChatOpening => Current.ChatOpening;

    private static readonly Dictionary<string, string> AreaNames = new()
    {
        ["receitas"] = "Receitas",
        ["despesas"] = "Despesas",
        ["metas"] = "Metas",
        ["investimentos"] = "Investimentos",
    };

    /// <summary>
    /// Bloco que o Resumo recebe com o que cada área concluiu (fan-in).
    /// Área com null = a análise dela falhou.
    /// </summary>
    public string AreasBlock(IEnumerable<(string Section, FinancialAnalysis? Analysis)> areas)
    {
        var lines = new List<string> { Current.AreasHeader, "" };
        foreach (var (section, analysis) in areas.OrderBy(a => a.Section))
        {
            var name = AreaNames.GetValueOrDefault(section, section);
            if (analysis is null)
            {
                lines.Add($"{name}: análise indisponível agora.");
                continue;
            }
            // Sem destaques (modelo não preencheu): usa o primeiro parágrafo.
            var highlights = analysis.OverviewHighlights is { Count: > 0 } d ? d : analysis.Topics.Take(1).ToList();
            lines.Add($"{name}:");
            lines.AddRange(highlights.Select(x => $"- {x}"));
        }
        return string.Join("\n", lines);
    }

    /// <summary>Muda sempre que o texto dos prompts muda (usada na chave do cache).</summary>
    public string Version()
    {
        var p = Current;
        var text = string.Join("\u0001",
            SystemPromptOptions.JoinLines(p.Rules),
            string.Join("\u0002", p.Sections.OrderBy(s => s.Key).Select(s => s.Key + "=" + SystemPromptOptions.JoinLines(s.Value))),
            SystemPromptOptions.JoinLines(p.AnalysisFormat),
            p.FactsHeader,
            p.AreasHeader);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
    }

    private string BuildSystemPrompt(string section, DateOnly today, List<string> format) =>
        $"{SystemPromptOptions.JoinLines(Current.Rules)}\nHoje é {today:yyyy-MM-dd}.\n\n" +
        $"{SystemPromptOptions.JoinLines(Current.Sections[section])}\n{SystemPromptOptions.JoinLines(format)}";
}
