// =====================================================================
// ANALYSIS OPTIONS (configuração das análises)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: FinancialAnalyst, AnalysisValidator
//
// Seção "Analise" do configs.json (raiz do repositório).
// =====================================================================

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MyFinance.Application.Common;

namespace MyFinance.Application.Ai.Options;

public class AnalysisOptions
{
    public const string SectionName = "Analise";

    [ConfigurationKeyName("CacheMinutos")]
    public int CacheMinutes { get; set; } = 60;
    [ConfigurationKeyName("TentativasExtras")]
    public int ExtraAttempts { get; set; } = 1;
    [ConfigurationKeyName("MaxTopicos")]
    public int MaxTopics { get; set; } = 5;
    public int MaxInsights { get; set; } = 4;
    [ConfigurationKeyName("MaxSugestoesDeMetas")]
    public int MaxSuggestedGoals { get; set; } = 3;
    /// <summary>true: o Resumo lê as análises das 4 áreas (fan-in). false: 1 chamada só.</summary>
    [ConfigurationKeyName("ResumoUsaEspecialistas")]
    public bool OverviewUsesSpecialists { get; set; } = true;
    /// <summary>Quantos destaques cada área entrega ao Resumo.</summary>
    [ConfigurationKeyName("MaxDestaquesParaResumo")]
    public int MaxHighlightsForOverview { get; set; } = 4;
}

public class AnalysisOptionsValidator : IValidateOptions<AnalysisOptions>
{
    public ValidateOptionsResult Validate(string? name, AnalysisOptions o)
    {
        var errors = new List<string>();
        if (o.CacheMinutes < 0) errors.Add("Analise.CacheMinutos não pode ser negativo (0 desliga o cache).");
        if (o.ExtraAttempts < 0) errors.Add("Analise.TentativasExtras não pode ser negativo.");
        if (o.MaxTopics <= 0) errors.Add("Analise.MaxTopicos precisa ser maior que zero.");
        if (o.MaxInsights < 0) errors.Add("Analise.MaxInsights não pode ser negativo.");
        if (o.MaxSuggestedGoals < 0) errors.Add("Analise.MaxSugestoesDeMetas não pode ser negativo.");
        if (o.MaxHighlightsForOverview < 0) errors.Add("Analise.MaxDestaquesParaResumo não pode ser negativo.");
        return OptionsValidation.Result(errors, "configs.json");
    }
}
