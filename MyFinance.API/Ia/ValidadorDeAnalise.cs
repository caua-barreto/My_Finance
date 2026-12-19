// =====================================================================
// VALIDADOR DE ANÁLISE
//
// O modelo devolve JSON, mas nada garante que venha certo. Aqui o texto
// vira uma Analise limpa: campos obrigatórios, limites de quantidade,
// tons válidos e sugestões de metas plausíveis e não repetidas.
// =====================================================================

using System.Text.Json;
using System.Text.RegularExpressions;

namespace MyFinance.API.Ia;

public class FormatoInvalidoException(string mensagem) : Exception(mensagem);

public static partial class ValidadorDeAnalise
{
    private static readonly HashSet<string> Tons = ["alerta", "positivo", "dica"];

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex FormatoPrazo();

    private record Bruta(List<string>? Paragrafos, List<Insight>? Insights, List<MetaSugerida>? SugestoesDeMetas, List<string>? ParaOResumo);

    public static Analise Validar(string json, IEnumerable<string> metasExistentes, DateOnly hoje, DateTime agora, AnaliseOpcoes? limites = null, string? secao = null)
    {
        limites ??= new AnaliseOpcoes();
        Bruta? bruta;
        try
        {
            bruta = JsonSerializer.Deserialize<Bruta>(json, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            throw new FormatoInvalidoException("A resposta não é um JSON válido.");
        }

        var paragrafos = (bruta?.Paragrafos ?? [])
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .Take(limites.MaxParagrafos)
            .ToList();
        if (paragrafos.Count == 0)
            throw new FormatoInvalidoException("A resposta não tem parágrafos.");

        var insights = (bruta!.Insights ?? [])
            .Where(i => i is not null && Tons.Contains(i.Tom?.Trim().ToLowerInvariant() ?? "")
                        && !string.IsNullOrWhiteSpace(i.Titulo) && !string.IsNullOrWhiteSpace(i.Texto))
            .Select(i => new Insight(i.Tom.Trim().ToLowerInvariant(), i.Titulo.Trim(), i.Texto.Trim()))
            .Take(limites.MaxInsights)
            .ToList();

        var mesAtual = hoje.ToString("yyyy-MM");
        var nomesUsados = metasExistentes.Select(Normalizar).ToHashSet();
        var sugestoes = new List<MetaSugerida>();
        foreach (var s in bruta.SugestoesDeMetas ?? [])
        {
            if (sugestoes.Count >= limites.MaxSugestoesDeMetas) break;
            if (s is null || string.IsNullOrWhiteSpace(s.Nome) || s.Alvo <= 0) continue;
            var prazo = s.Prazo?.Trim() ?? "";
            if (!FormatoPrazo().IsMatch(prazo) || string.CompareOrdinal(prazo, mesAtual) <= 0) continue;
            if (!nomesUsados.Add(Normalizar(s.Nome))) continue; // repetida ou já existe
            sugestoes.Add(new MetaSugerida(s.Nome.Trim(), Math.Round(s.Alvo, 2), prazo, s.Motivo?.Trim() ?? ""));
        }

        // Destaques para o Resumo: só fazem sentido nas seções de área.
        var paraOResumo = secao == "resumo" ? [] : (bruta.ParaOResumo ?? [])
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Select(d => d.Trim())
            .Take(limites.MaxDestaquesParaResumo)
            .ToList();

        return new Analise(paragrafos, agora, insights, sugestoes, paraOResumo);
    }

    /// <summary>Compara nomes sem acento, caixa ou espaços extras.</summary>
    public static string Normalizar(string texto)
    {
        var semAcento = new string(texto.Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .ToArray());
        return Regex.Replace(semAcento.ToLowerInvariant(), @"\s+", " ").Trim();
    }
}
