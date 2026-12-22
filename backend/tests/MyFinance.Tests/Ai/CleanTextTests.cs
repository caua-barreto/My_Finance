// =====================================================================
// CLEAN TEXT TESTS (estilo dos textos da IA)
// =====================================================================

using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Options;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.Ai;

public class CleanTextTests
{
    [Theory]
    [InlineData("R$ 10,00 — uma estimativa, não um valor fechado.", "R$ 10,00, uma estimativa, não um valor fechado.")]
    [InlineData("Aluguel – o maior peso – segue igual.", "Aluguel, o maior peso, segue igual.")]
    [InlineData("**Ritmo:** 19,5% acima.", "**Ritmo:** 19,5% acima.")]
    [InlineData("**Ritmo: 19,5% acima.", "Ritmo: 19,5% acima.")]
    [InlineData("Valor  com   espaços .", "Valor com espaços.")]
    [InlineData("— Mercado\n— Lazer", "- Mercado\n- Lazer")]
    public void Fixes_dashes_loose_bold_and_spaces(string input, string expected) =>
        Assert.Equal(expected, AnalysisValidator.CleanText(input));

    [Fact]
    public void Validator_cleans_topics_and_respects_the_maximum()
    {
        var json = """
            { "topicos": ["**A:** um — dois", "**B:** b", "**C:** c", "**D:** d", "**E:** e", "**F:** f"],
              "insights": [{ "tom": "dica", "titulo": "**T", "texto": "x — y" }] }
            """;

        var a = AnalysisValidator.Validate(json, [], new DateOnly(2026, 12, 19), DateTime.UtcNow, new AnalysisOptions { MaxTopics = 5 });

        Assert.Equal(5, a.Topics.Count);
        Assert.Equal("**A:** um, dois", a.Topics[0]);
        Assert.Equal("T", a.Insights[0].Title);
        Assert.Equal("x, y", a.Insights[0].Text);
    }

    [Fact]
    public void Real_system_prompt_asks_for_topics_and_forbids_dashes()
    {
        var p = TestConfiguration.Read<SystemPromptOptions>(SystemPromptOptions.SectionName);

        Assert.Contains("\"topicos\"", SystemPromptOptions.JoinLines(p.AnalysisFormat));
        Assert.DoesNotContain("paragrafos", SystemPromptOptions.JoinLines(p.AnalysisFormat));
        Assert.Contains("travessão", SystemPromptOptions.JoinLines(p.Rules));
    }
}
