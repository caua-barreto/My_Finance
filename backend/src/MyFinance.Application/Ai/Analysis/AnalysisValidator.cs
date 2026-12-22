// =====================================================================
// ANALYSIS VALIDATOR (validador de análise)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: FinancialAnalyst, ChatAgent
//
// O modelo devolve JSON, mas nada garante que venha certo. Aqui o texto
// vira uma FinancialAnalysis limpa: campos obrigatórios, limites de quantidade,
// tons válidos e sugestões de metas plausíveis e não repetidas.
//
// CleanText é a garantia de estilo que não depende do prompt:
// sem travessão explicativo e sem "**" solto.
// =====================================================================

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Options;

namespace MyFinance.Application.Ai.Analysis;

public class InvalidAnalysisFormatException(string message) : Exception(message);

public static partial class AnalysisValidator
{
    private static readonly HashSet<string> Tones = ["alerta", "positivo", "dica"];

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex DeadlineFormat();

    /// <summary>Travessão (— ou –) usado como marcador no começo da linha.</summary>
    [GeneratedRegex(@"^[ \t]*[—–][ \t]*", RegexOptions.Multiline)]
    private static partial Regex ListDash();

    /// <summary>Travessão no meio da frase (aposto): vira vírgula.</summary>
    [GeneratedRegex(@"[ \t]*[—–][ \t]*")]
    private static partial Regex Dash();

    [GeneratedRegex(@"[ \t]+([,.;:])")]
    private static partial Regex SpaceBeforePunctuation();

    [GeneratedRegex(@",(\s*,)+")]
    private static partial Regex RepeatedCommas();

    [GeneratedRegex(@"[ \t]{2,}")]
    private static partial Regex RepeatedSpaces();

    private record RawAnalysis([property: JsonPropertyName("topicos")] List<string>? Topics, List<Insight>? Insights, [property: JsonPropertyName("sugestoesDeMetas")] List<SuggestedGoal>? SuggestedGoals, [property: JsonPropertyName("paraOResumo")] List<string>? OverviewHighlights);

    public static FinancialAnalysis Validate(string json, IEnumerable<string> existingGoals, DateOnly today, DateTime now, AnalysisOptions? limits = null, string? section = null)
    {
        limits ??= new AnalysisOptions();
        RawAnalysis? raw;
        try
        {
            raw = JsonSerializer.Deserialize<RawAnalysis>(json, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            throw new InvalidAnalysisFormatException("A resposta não é um JSON válido.");
        }

        var topics = CleanList(raw?.Topics, limits.MaxTopics);
        if (topics.Count == 0)
            throw new InvalidAnalysisFormatException("A resposta não tem tópicos.");

        var insights = (raw!.Insights ?? [])
            .Where(i => i is not null && Tones.Contains(i.Tone?.Trim().ToLowerInvariant() ?? "")
                        && !string.IsNullOrWhiteSpace(i.Title) && !string.IsNullOrWhiteSpace(i.Text))
            .Select(i => new Insight(i.Tone.Trim().ToLowerInvariant(), CleanText(i.Title), CleanText(i.Text)))
            .Take(limits.MaxInsights)
            .ToList();

        var currentMonth = today.ToString("yyyy-MM");
        var usedNames = existingGoals.Select(Normalize).ToHashSet();
        var suggestions = new List<SuggestedGoal>();
        foreach (var s in raw.SuggestedGoals ?? [])
        {
            if (suggestions.Count >= limits.MaxSuggestedGoals) break;
            if (s is null || string.IsNullOrWhiteSpace(s.Name) || s.Target <= 0) continue;
            var deadline = s.Deadline?.Trim() ?? "";
            if (!DeadlineFormat().IsMatch(deadline) || string.CompareOrdinal(deadline, currentMonth) <= 0) continue;
            var name = CleanText(s.Name).Replace("**", "");
            if (!usedNames.Add(Normalize(name))) continue; // repetida ou já existe
            suggestions.Add(new SuggestedGoal(name, Math.Round(s.Target, 2), deadline, CleanText(s.Reason ?? "")));
        }

        // Destaques para o Resumo: só fazem sentido nas seções de área.
        var overviewHighlights = section == "resumo" ? [] : CleanList(raw.OverviewHighlights, limits.MaxHighlightsForOverview);

        return new FinancialAnalysis(topics, now, insights, suggestions, overviewHighlights);
    }

    /// <summary>
    /// Ajusta o estilo de qualquer texto da IA (análise ou chat):
    /// - travessão de marcador no começo da linha vira "- " (lista);
    /// - travessão no meio da frase (aposto explicativo) vira vírgula;
    /// - "**" com número ímpar de marcadores é removido, para não aparecer solto na tela;
    /// - espaços repetidos e vírgulas duplicadas são limpos. Quebras de linha são mantidas.
    /// </summary>
    public static string CleanText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        var t = ListDash().Replace(text, "- ");
        t = Dash().Replace(t, ", ");
        t = SpaceBeforePunctuation().Replace(t, "$1");
        t = RepeatedCommas().Replace(t, ",");

        var markers = (t.Length - t.Replace("**", "").Length) / 2;
        if (markers % 2 == 1) t = t.Replace("**", "");

        t = RepeatedSpaces().Replace(t, " ");
        return t.Trim();
    }

    private static List<string> CleanList(IEnumerable<string>? texts, int max) =>
        (texts ?? [])
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(CleanText)
            .Where(t => t.Length > 0)
            .Take(max)
            .ToList();

    /// <summary>Compara nomes sem acento, caixa ou espaços extras.</summary>
    public static string Normalize(string text)
    {
        var withoutAccents = new string(text.Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .ToArray());
        return Regex.Replace(withoutAccents.ToLowerInvariant(), @"\s+", " ").Trim();
    }
}
