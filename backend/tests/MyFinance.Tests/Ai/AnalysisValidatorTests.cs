// =====================================================================
// ANALYSIS VALIDATOR TESTS (o que é aceito e descartado da resposta da IA)
// =====================================================================

using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Dtos;

namespace MyFinance.Tests.Ai;

public class AnalysisValidatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 19);

    private static FinancialAnalysis Validate(string json, params string[] goals) =>
        AnalysisValidator.Validate(json, goals, Today, new DateTime(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc));

    [Fact]
    public void Accepts_valid_json_and_drops_invalid_tones()
    {
        var a = Validate("""
            { "topicos": ["Um.", "  ", "Dois."],
              "insights": [{ "tom": "Alerta", "titulo": "T", "texto": "X" }, { "tom": "bravo", "titulo": "T", "texto": "X" }],
              "sugestoesDeMetas": [] }
            """);

        Assert.Equal(["Um.", "Dois."], a.Topics);
        Assert.Single(a.Insights);
        Assert.Equal("alerta", a.Insights[0].Tone);
    }

    [Fact]
    public void Rejects_invalid_json_or_missing_topics()
    {
        Assert.Throws<InvalidAnalysisFormatException>(() => Validate("isto não é json"));
        Assert.Throws<InvalidAnalysisFormatException>(() => Validate("""{ "topicos": [] }"""));
    }

    [Fact]
    public void Drops_suggestions_that_are_repeated_in_the_past_or_without_amount()
    {
        var a = Validate("""
            { "topicos": ["Ok."],
              "sugestoesDeMetas": [
                { "nome": "Reserva de Emergência", "alvo": 20000, "prazo": "2027-12", "motivo": "m" },
                { "nome": "Viagem", "alvo": 5000, "prazo": "2026-11", "motivo": "m" },
                { "nome": "Carro", "alvo": 0, "prazo": "2028-01", "motivo": "m" },
                { "nome": "Curso", "alvo": 3000, "prazo": "2027-13", "motivo": "m" },
                { "nome": "Notebook novo", "alvo": 7000, "prazo": "2027-06", "motivo": "m" }
              ] }
            """, "reserva de emergencia");

        var s = Assert.Single(a.SuggestedGoals);
        Assert.Equal("Notebook novo", s.Name);
    }
}
