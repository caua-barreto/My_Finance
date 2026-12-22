// =====================================================================
// CONFIGURATION FILES TESTS (configs.json e system_prompt.json são válidos)
// =====================================================================

using Microsoft.Extensions.Configuration;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.Ai.Prompts;
using MyFinance.Infrastructure.Ai;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.Ai;

public class ConfigurationFilesTests
{
    [Fact]
    public void Configs_json_is_read_and_valid()
    {
        var o = TestConfiguration.Read<AiModelOptions>(AiModelOptions.SectionName);

        Assert.False(string.IsNullOrWhiteSpace(o.Model));
        Assert.True(new AiModelOptionsValidator().Validate(null, o).Succeeded);
        Assert.True(new AnalysisOptionsValidator().Validate(null, TestConfiguration.Read<AnalysisOptions>(AnalysisOptions.SectionName)).Succeeded);
        Assert.True(new ChatOptionsValidator().Validate(null, TestConfiguration.Read<ChatOptions>(ChatOptions.SectionName)).Succeeded);
        Assert.Null(o.ApiKey); // a chave nunca fica no arquivo
    }

    [Fact]
    public void System_prompt_json_has_the_five_sections_and_asks_for_json()
    {
        var p = TestConfiguration.Read<SystemPromptOptions>(SystemPromptOptions.SectionName);

        var result = new SystemPromptOptionsValidator().Validate(null, p);

        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal(SpecialistPrompts.Sections.OrderBy(s => s), p.Sections.Keys.OrderBy(s => s));
    }

    [Fact]
    public void Validator_reports_missing_section_and_format_without_json()
    {
        var p = TestConfiguration.Read<SystemPromptOptions>(SystemPromptOptions.SectionName);
        p.Sections.Remove("metas");
        p.AnalysisFormat = ["Responda com um objeto."];

        var result = new SystemPromptOptionsValidator().Validate(null, p);

        Assert.False(result.Succeeded);
        Assert.Contains("SystemPrompt.Secoes.metas", result.FailureMessage);
        Assert.Contains("'json'", result.FailureMessage);
    }

    [Fact]
    public void Request_body_uses_temperature_or_effort_depending_on_the_mode()
    {
        var msgs = new[] { new AiMessage("user", "oi") };
        var notThinking = DeepSeekProvider.BuildBody(new AiModelOptions { Temperature = 0.7 }, msgs, json: true);
        var thinking = DeepSeekProvider.BuildBody(new AiModelOptions { Think = true, ReasoningEffort = "max" }, msgs, json: false);

        Assert.Equal(0.7, (double)notThinking["temperature"]!);
        Assert.Equal("json_object", (string)notThinking["response_format"]!["type"]!);
        Assert.Equal("disabled", (string)notThinking["thinking"]!["type"]!);
        Assert.Null(thinking["temperature"]);
        Assert.Equal("max", (string)thinking["reasoning_effort"]!);
        Assert.Equal("enabled", (string)thinking["thinking"]!["type"]!);
    }

    [Fact]
    public void Editing_the_prompt_changes_the_cache_key()
    {
        var prompt = new FixedOptionsMonitor<SystemPromptOptions>(TestConfiguration.Read<SystemPromptOptions>(SystemPromptOptions.SectionName));
        var analyst = TestConfiguration.CreateAnalyst(new HeldAiProvider(), prompt: prompt);
        var ctx = new FinancialContext("dez/26");
        var today = new DateOnly(2026, 12, 19);

        var before = analyst.CacheKey("despesas", ctx, today);
        prompt.CurrentValue = TestConfiguration.Read<SystemPromptOptions>(SystemPromptOptions.SectionName);
        prompt.CurrentValue.Rules.Add("- Seja ainda mais breve.");

        Assert.NotEqual(before, analyst.CacheKey("despesas", ctx, today));
    }
}
