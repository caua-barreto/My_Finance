namespace MyFinance.Application.Ai.Dtos;

public record Insight(string Tom, string Titulo, string Texto);

public record MetaSugerida(string Nome, decimal Alvo, string Prazo, string Motivo);

/// <summary>
/// ParaOResumo: destaques curtos que um especialista de área entrega ao
/// especialista do Resumo (fan-in). O frontend ignora esse campo.
/// </summary>
public record Analise(
    List<string> Topicos,
    DateTime GeradaEm,
    List<Insight> Insights,
    List<MetaSugerida> SugestoesDeMetas,
    List<string>? ParaOResumo = null);
