// =====================================================================
// FINANCIAL ANALYST (analista financeiro por IA: o orquestrador)
//
// O QUE FAZ: gera o texto de análise de cada aba.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: AiEndpoints (POST /api/ia/analise)
//
// FLUXO:
//   contexto ─► folha de fatos (C#) ─► prompt do especialista ─► modelo
//            ─► validação ─► cache ─► tela
// O modelo nunca faz contas e nunca grava nada: só escreve texto.
//
// Pedidos iguais ao mesmo tempo esperam a MESMA geração (AnalysisInFlightCalls),
// então o modelo é chamado uma vez só.
//
// RESUMO (fan-in: várias análises viram a entrada de uma):
//   receitas ──────┐
//   despesas ──────┤ em paralelo,
//   metas ─────────┤ com cache     ─► destaques ─► prompt do Resumo ─► análise final
//   investimentos ─┘
// Uma área que falha vira "indisponível" e não derruba as outras.
// =====================================================================

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Facts;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.Ai.Prompts;

namespace MyFinance.Application.Ai.Analysis;

public class FinancialAnalyst(
    IAiProvider provider,
    SpecialistPrompts prompts,
    IMemoryCache cache,
    AnalysisInFlightCalls inFlight,
    IOptionsMonitor<AnalysisOptions> analysisOptions,
    IOptionsMonitor<AiModelOptions> modelOptions,
    TimeProvider clock,
    ILogger<FinancialAnalyst> log)
{
    public bool IsConfigured => provider.IsConfigured;

    public async Task<FinancialAnalysis> AnalyzeAsync(string section, FinancialContext context, CancellationToken ct)
    {
        var today = Today();
        var key = CacheKey(section, context, today);
        if (cache.TryGetValue(key, out FinancialAnalysis? cached) && cached is not null)
        {
            log.LogInformation("Análise de {Secao} servida do cache", section);
            return cached;
        }

        if (section == "resumo" && analysisOptions.CurrentValue.OverviewUsesSpecialists)
            return await AnalyzeOverviewAsync(key, context, today, ct);

        // A geração compartilhada não usa o ct de quem pediu primeiro: se ele
        // desistir, os outros que esperam o mesmo resultado não são afetados.
        // Cada pedido só para de ESPERAR quando o próprio ct é cancelado.
        var generation = inFlight.GetOrStart(key, () => GenerateAndCacheAsync(key, section, context, today));
        return await generation.WaitAsync(ct);
    }

    /// <summary>Fan-in: 4 áreas em paralelo → destaques → chamada final do Resumo.</summary>
    private async Task<FinancialAnalysis> AnalyzeOverviewAsync(string key, FinancialContext context, DateOnly today, CancellationToken ct)
    {
        var areas = await Task.WhenAll(ContextSplitter.Split(context)
            .Select(async part => (Section: part.Key, Analysis: await TryAnalyzeAreaAsync(part.Key, part.Value, ct))));

        var isComplete = areas.All(a => a.Analysis is not null);
        var block = prompts.AreasBlock(areas);

        // Resumo parcial: chave própria na deduplicação e fora do cache, para
        // a próxima visita tentar de novo a área que falhou.
        var generation = inFlight.GetOrStart(isComplete ? key : key + ":parcial",
            () => GenerateAndCacheAsync(key, "resumo", context, today, extra: block, store: isComplete));
        return await generation.WaitAsync(ct);
    }

    private async Task<FinancialAnalysis?> TryAnalyzeAreaAsync(string section, FinancialContext context, CancellationToken ct)
    {
        try
        {
            return await AnalyzeAsync(section, context, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning("Análise de {Secao} falhou dentro do Resumo ({Erro})", section, e.GetType().Name);
            return null;
        }
    }

    /// <summary>
    /// Chave do cache: seção + dia + modelo + versão do prompt + dados.
    /// Trocar o modelo ou editar o system_prompt.json invalida as análises antigas.
    /// </summary>
    public string CacheKey(string section, FinancialContext context, DateOnly today) =>
        $"analise:{section}:{today:yyyy-MM-dd}:{modelOptions.CurrentValue.Model}:{prompts.Version()}:{Hash(context)}";

    private async Task<FinancialAnalysis> GenerateAndCacheAsync(
        string key, string section, FinancialContext context, DateOnly today, string? extra = null, bool store = true)
    {
        var options = analysisOptions.CurrentValue;
        var facts = prompts.FactsMessage(FactSheetBuilder.Build(context));
        var messages = new List<AiMessage>
        {
            new("system", prompts.AnalysisSystemPrompt(section, today)),
            new("user", extra is null ? facts : $"{facts}\n\n{extra}"),
        };
        var goals = context.Goals?.Select(m => m.Name).ToList() ?? [];

        var stopwatch = Stopwatch.StartNew();
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                var json = await provider.CompleteAsync(messages, json: true, CancellationToken.None);
                var analysis = AnalysisValidator.Validate(json, goals, today, clock.GetUtcNow().UtcDateTime, options, section);
                log.LogInformation("Análise de {Secao} gerada em {Ms} ms", section, stopwatch.ElapsedMilliseconds);
                if (store && options.CacheMinutes > 0)
                    cache.Set(key, analysis, TimeSpan.FromMinutes(options.CacheMinutes));
                return analysis;
            }
            catch (Exception e) when (e is InvalidAnalysisFormatException or EmptyAiResponseException && attempt < options.ExtraAttempts)
            {
                log.LogWarning("Análise de {Secao} veio em formato inválido; tentando de novo", section);
            }
        }
    }

    private DateOnly Today() => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    private static string Hash(FinancialContext context) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(context))));
}
