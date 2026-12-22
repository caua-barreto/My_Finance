using Microsoft.Extensions.Options;
using MyFinance.Application.Common;

namespace MyFinance.Application.Ai.Options;

public class AnaliseOpcoes
{
    public const string Secao = "Analise";

    public int CacheMinutos { get; set; } = 60;
    public int TentativasExtras { get; set; } = 1;
    public int MaxTopicos { get; set; } = 5;
    public int MaxInsights { get; set; } = 4;
    public int MaxSugestoesDeMetas { get; set; } = 3;
    /// <summary>true: o Resumo lê as análises das 4 áreas (fan-in). false: 1 chamada só.</summary>
    public bool ResumoUsaEspecialistas { get; set; } = true;
    /// <summary>Quantos destaques cada área entrega ao Resumo.</summary>
    public int MaxDestaquesParaResumo { get; set; } = 4;
}

public class ValidarAnalise : IValidateOptions<AnaliseOpcoes>
{
    public ValidateOptionsResult Validate(string? name, AnaliseOpcoes o)
    {
        var erros = new List<string>();
        if (o.CacheMinutos < 0) erros.Add("Analise.CacheMinutos não pode ser negativo (0 desliga o cache).");
        if (o.TentativasExtras < 0) erros.Add("Analise.TentativasExtras não pode ser negativo.");
        if (o.MaxTopicos <= 0) erros.Add("Analise.MaxTopicos precisa ser maior que zero.");
        if (o.MaxInsights < 0) erros.Add("Analise.MaxInsights não pode ser negativo.");
        if (o.MaxSugestoesDeMetas < 0) erros.Add("Analise.MaxSugestoesDeMetas não pode ser negativo.");
        if (o.MaxDestaquesParaResumo < 0) erros.Add("Analise.MaxDestaquesParaResumo não pode ser negativo.");
        return ValidacaoDeOpcoes.Resultado(erros, "configs.json");
    }
}
