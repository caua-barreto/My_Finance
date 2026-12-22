// =====================================================================
// AI STATEMENT EXTRACTOR (extração de lançamentos por IA)
//
// O QUE FAZ: transforma texto livre (PDF ou OCR) em lançamentos.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: StatementImportService
//
// Proteções:
//   · o texto vai entre <<<ARQUIVO>>> e <<<FIM>>> e o prompt diz que é só dado;
//   · a resposta é conferida item a item (data válida, valor ≠ 0, descrição);
//   · nada disso grava no banco: vira proposta para a pessoa revisar.
// =====================================================================

using System.Text.Json;
using Microsoft.Extensions.Options;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.Common;
using MyFinance.Application.StatementImport.Readers;

namespace MyFinance.Application.StatementImport;

public class AiStatementExtractor(IAiProvider provider, IOptionsMonitor<SystemPromptOptions> prompts)
{
    private const int MaxCharactersPerPage = 12_000;

    public bool IsConfigured => provider.IsConfigured;

    public async Task<List<ParsedEntry>> ExtractAsync(string text, int likelyYear, IReadOnlyCollection<string> categories, CancellationToken ct)
    {
        if (text.Length > MaxCharactersPerPage) text = text[..MaxCharactersPerPage];
        var userMessage =
            $"ANO_PROVAVEL: {likelyYear}\n" +
            $"CATEGORIAS_EXISTENTES: {string.Join(", ", categories.Take(40))}\n\n" +
            $"<<<ARQUIVO>>>\n{text.Replace("<<<FIM>>>", "")}\n<<<FIM>>>";

        var response = await provider.CompleteAsync(
            [new("system", SystemPromptOptions.JoinLines(prompts.CurrentValue.StatementExtraction)), new("user", userMessage)],
            json: true, ct);
        return Parse(response);
    }

    public async Task<ColumnMap?> MapColumnsAsync(string sample, CancellationToken ct)
    {
        var response = await provider.CompleteAsync(
            [
                new("system", SystemPromptOptions.JoinLines(prompts.CurrentValue.ColumnMapping)),
                new("user", $"<<<ARQUIVO>>>\n{sample.Replace("<<<FIM>>>", "")}\n<<<FIM>>>"),
            ],
            json: true, ct);
        try
        {
            using var doc = JsonDocument.Parse(response);
            int? Index(string name) =>
                doc.RootElement.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) && i >= 0 ? i : null;
            var date = Index("data");
            var description = Index("descricao");
            var amount = Index("valor");
            var credit = Index("credito");
            var debit = Index("debito");
            if (date is null || description is null || (amount is null && (credit is null || debit is null))) return null;
            return new ColumnMap(date.Value, description.Value, amount, credit, debit);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Lê {"lancamentos":[...]} descartando itens incompletos.</summary>
    public static List<ParsedEntry> Parse(string json)
    {
        var parsed = new List<ParsedEntry>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("lancamentos", out var list) || list.ValueKind != JsonValueKind.Array)
                return parsed;
            foreach (var item in list.EnumerateArray().Take(500))
            {
                if (item.ValueKind != JsonValueKind.Object) continue;
                string? TextField(string name) => item.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
                var date = BrazilianTextParser.ParseDate(TextField("data"));
                decimal? amount = item.TryGetProperty("valor", out var v) ? v.ValueKind switch
                {
                    JsonValueKind.Number => v.GetDecimal(),
                    JsonValueKind.String => BrazilianTextParser.ParseAmount(v.GetString()),
                    _ => null,
                } : null;
                var description = TextField("descricao")?.Trim();
                if (date is null || amount is null or 0 || string.IsNullOrWhiteSpace(description)) continue;
                var category = TextField("categoria")?.Trim();
                parsed.Add(new(date.Value, Math.Round(amount.Value, 2), Truncate(description, 120), string.IsNullOrWhiteSpace(category) ? null : Truncate(category, 40)));
            }
        }
        catch (JsonException) { /* resposta fora do formato: nenhum lançamento */ }
        return parsed;
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];
}
