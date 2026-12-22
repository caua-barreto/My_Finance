// =====================================================================
// PER SECTION AI PROVIDER (IA falsa que responde conforme a seção do prompt)
// =====================================================================

using System.Collections.Concurrent;
using MyFinance.Application.Ai;

namespace MyFinance.Tests.Support;

/// <summary>Provedor falso que responde conforme a seção do prompt de sistema e registra cada chamada.</summary>
public class PerSectionAiProvider(Func<string, string?> respond) : IAiProvider
{
    private static readonly (string Marker, string Section)[] Markers =
    [
        ("SEÇÃO: Resumo", "resumo"), ("SEÇÃO: Receitas", "receitas"), ("SEÇÃO: Despesas", "despesas"),
        ("SEÇÃO: Metas", "metas"), ("SEÇÃO: Investimentos", "investimentos"),
    ];

    public ConcurrentQueue<(string Section, IReadOnlyList<AiMessage> Messages)> Calls { get; } = new();
    public bool IsConfigured => true;

    public int CountFor(string section) => Calls.Count(c => c.Section == section);

    public Task<string> CompleteAsync(IReadOnlyList<AiMessage> messages, bool json, CancellationToken ct)
    {
        var section = Markers.First(m => messages[0].Content.Contains(m.Marker)).Section;
        Calls.Enqueue((section, messages));
        var response = respond(section);
        return response is null
            ? Task.FromException<string>(new AiProviderException("fora do ar"))
            : Task.FromResult(response);
    }

    /// <summary>Resposta padrão: cada área devolve um destaque com o próprio nome.</summary>
    public static string? Default(string section) => section == "resumo"
        ? """{ "topicos": ["Resumo final."], "insights": [{ "tom": "dica", "titulo": "T", "texto": "X" }] }"""
        : $$"""{ "topicos": ["Texto de {{section}}."], "paraOResumo": ["Destaque de {{section}}"] }""";
}
