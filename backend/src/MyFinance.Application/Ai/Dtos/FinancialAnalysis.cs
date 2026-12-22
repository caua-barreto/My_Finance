// =====================================================================
// FINANCIAL ANALYSIS (análise pronta: o que a IA devolve)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: FinancialAnalyst, AnalysisValidator, AiEndpoints
// =====================================================================

using System.Text.Json.Serialization;

namespace MyFinance.Application.Ai.Dtos;

public record Insight(
    [property: JsonPropertyName("tom")] string Tone,
    [property: JsonPropertyName("titulo")] string Title,
    [property: JsonPropertyName("texto")] string Text);

public record SuggestedGoal(
    [property: JsonPropertyName("nome")] string Name,
    [property: JsonPropertyName("alvo")] decimal Target,
    [property: JsonPropertyName("prazo")] string Deadline,
    [property: JsonPropertyName("motivo")] string Reason);

/// <summary>
/// OverviewHighlights: destaques curtos que um especialista de área entrega ao
/// especialista do Resumo (fan-in). O frontend ignora esse campo.
/// </summary>
public record FinancialAnalysis(
    [property: JsonPropertyName("topicos")] List<string> Topics,
    [property: JsonPropertyName("geradaEm")] DateTime GeneratedAt,
    List<Insight> Insights,
    [property: JsonPropertyName("sugestoesDeMetas")] List<SuggestedGoal> SuggestedGoals,
    [property: JsonPropertyName("paraOResumo")] List<string>? OverviewHighlights = null);
