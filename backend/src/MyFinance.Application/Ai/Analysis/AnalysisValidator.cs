// =====================================================================
// VALIDADOR DE ANÁLISE
//
// O modelo devolve JSON, mas nada garante que venha certo. Aqui o texto
// vira uma Analise limpa: campos obrigatórios, limites de quantidade,
// tons válidos e sugestões de metas plausíveis e não repetidas.
//
// LimparTexto é a garantia de estilo que não depende do prompt:
// sem travessão explicativo e sem "**" solto.
// =====================================================================

using System.Text.Json;
using System.Text.RegularExpressions;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Options;

namespace MyFinance.Application.Ai.Analysis;

public class FormatoInvalidoException(string mensagem) : Exception(mensagem);

public static partial class ValidadorDeAnalise
{
    private static readonly HashSet<string> Tons = ["alerta", "positivo", "dica"];

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex FormatoPrazo();

    /// <summary>Travessão (— ou –) usado como marcador no começo da linha.</summary>
    [GeneratedRegex(@"^[ \t]*[—–][ \t]*", RegexOptions.Multiline)]
    private static partial Regex TravessaoDeLista();

    /// <summary>Travessão no meio da frase (aposto): vira vírgula.</summary>
    [GeneratedRegex(@"[ \t]*[—–][ \t]*")]
    private static partial Regex Travessao();

    [GeneratedRegex(@"[ \t]+([,.;:])")]
    private static partial Regex EspacoAntesDePontuacao();

    [GeneratedRegex(@",(\s*,)+")]
    private static partial Regex VirgulasRepetidas();

    [GeneratedRegex(@"[ \t]{2,}")]
    private static partial Regex EspacosRepetidos();

    private record Bruta(List<string>? Topicos, List<Insight>? Insights, List<MetaSugerida>? SugestoesDeMetas, List<string>? ParaOResumo);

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

        var topicos = Limpos(bruta?.Topicos, limites.MaxTopicos);
        if (topicos.Count == 0)
            throw new FormatoInvalidoException("A resposta não tem tópicos.");

        var insights = (bruta!.Insights ?? [])
            .Where(i => i is not null && Tons.Contains(i.Tom?.Trim().ToLowerInvariant() ?? "")
                        && !string.IsNullOrWhiteSpace(i.Titulo) && !string.IsNullOrWhiteSpace(i.Texto))
            .Select(i => new Insight(i.Tom.Trim().ToLowerInvariant(), LimparTexto(i.Titulo), LimparTexto(i.Texto)))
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
            var nome = LimparTexto(s.Nome).Replace("**", "");
            if (!nomesUsados.Add(Normalizar(nome))) continue; // repetida ou já existe
            sugestoes.Add(new MetaSugerida(nome, Math.Round(s.Alvo, 2), prazo, LimparTexto(s.Motivo ?? "")));
        }

        // Destaques para o Resumo: só fazem sentido nas seções de área.
        var paraOResumo = secao == "resumo" ? [] : Limpos(bruta.ParaOResumo, limites.MaxDestaquesParaResumo);

        return new Analise(topicos, agora, insights, sugestoes, paraOResumo);
    }

    /// <summary>
    /// Ajusta o estilo de qualquer texto da IA (análise ou chat):
    /// - travessão de marcador no começo da linha vira "- " (lista);
    /// - travessão no meio da frase (aposto explicativo) vira vírgula;
    /// - "**" com número ímpar de marcadores é removido, para não aparecer solto na tela;
    /// - espaços repetidos e vírgulas duplicadas são limpos. Quebras de linha são mantidas.
    /// </summary>
    public static string LimparTexto(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return "";

        var t = TravessaoDeLista().Replace(texto, "- ");
        t = Travessao().Replace(t, ", ");
        t = EspacoAntesDePontuacao().Replace(t, "$1");
        t = VirgulasRepetidas().Replace(t, ",");

        var marcadores = (t.Length - t.Replace("**", "").Length) / 2;
        if (marcadores % 2 == 1) t = t.Replace("**", "");

        t = EspacosRepetidos().Replace(t, " ");
        return t.Trim();
    }

    private static List<string> Limpos(IEnumerable<string>? textos, int maximo) =>
        (textos ?? [])
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(LimparTexto)
            .Where(t => t.Length > 0)
            .Take(maximo)
            .ToList();

    /// <summary>Compara nomes sem acento, caixa ou espaços extras.</summary>
    public static string Normalizar(string texto)
    {
        var semAcento = new string(texto.Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .ToArray());
        return Regex.Replace(semAcento.ToLowerInvariant(), @"\s+", " ").Trim();
    }
}
