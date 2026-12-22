// =====================================================================
// TEST CONFIGURATION (lê os arquivos de configuração reais da raiz)
// =====================================================================

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.Ai.Prompts;

namespace MyFinance.Tests.Support;

/// <summary>Lê os configs.json e system_prompt.json reais da raiz do repositório.</summary>
public static class TestConfiguration
{
    public static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "configs.json")))
            folder = folder.Parent;
        return folder?.FullName ?? throw new FileNotFoundException("configs.json não encontrado acima da pasta de testes.");
    }

    public static IConfiguration Load() => new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(Root(), "configs.json"))
        .AddJsonFile(Path.Combine(Root(), "system_prompt.json"))
        .Build();

    public static T Read<T>(string section) where T : new() =>
        Load().GetSection(section).Get<T>() ?? new T();

    public static FinancialAnalyst CreateAnalyst(
        IAiProvider provider,
        AnalysisInFlightCalls? inFlight = null,
        FixedOptionsMonitor<SystemPromptOptions>? prompt = null,
        IMemoryCache? cache = null,
        Action<AnalysisOptions>? analysis = null)
    {
        var analysisOptions = Read<AnalysisOptions>(AnalysisOptions.SectionName);
        analysis?.Invoke(analysisOptions);
        return new(provider,
            new SpecialistPrompts(prompt ?? new FixedOptionsMonitor<SystemPromptOptions>(Read<SystemPromptOptions>(SystemPromptOptions.SectionName))),
            cache ?? new MemoryCache(new MemoryCacheOptions()),
            inFlight ?? new AnalysisInFlightCalls(),
            new FixedOptionsMonitor<AnalysisOptions>(analysisOptions),
            new FixedOptionsMonitor<AiModelOptions>(Read<AiModelOptions>(AiModelOptions.SectionName)),
            new FixedClock(),
            NullLogger<FinancialAnalyst>.Instance);
    }
}
