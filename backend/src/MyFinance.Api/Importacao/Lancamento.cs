// =====================================================================
// IMPORTAÇÃO: tipos comuns e conversões de texto
//
// Todo leitor (OFX, CSV, Excel, PDF, OCR) devolve LancamentoLido:
//   valor NEGATIVO = saída (despesa) · POSITIVO = entrada (receita)
// O ServicoDeImportacao transforma isso em Propostas para a tela de revisão.
// =====================================================================

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MyFinance.API.Importacao;

public record LancamentoLido(DateTime Data, decimal Valor, string Descricao, string? Categoria = null);

/// <summary>origem: ofx, csv, excel, pdf-texto ou ocr.</summary>
public record ResultadoDaLeitura(List<LancamentoLido> Lancamentos, List<string> Avisos, string Origem);

/// <summary>Arquivo que não deu para ler; a mensagem vai pronta para a tela.</summary>
public class ArquivoInvalidoException(string mensagem) : Exception(mensagem);

public static partial class Conversao
{
    private static readonly string[] FormatosDeData =
    [
        "dd/MM/yyyy", "d/M/yyyy", "dd/MM/yy", "d/M/yy", "yyyy-MM-dd", "dd-MM-yyyy", "dd.MM.yyyy",
        "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm:ss", "dd/MM/yyyy HH:mm", "dd/MM/yyyy HH:mm:ss", "yyyyMMdd",
    ];

    /// <summary>"1.234,56", "-45,90", "R$ 1.234,56", "1234.56", "(45,90)", "45,90 D" → decimal.</summary>
    public static decimal? Valor(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        var t = texto.Trim().Replace("R$", "", StringComparison.OrdinalIgnoreCase).Replace("\u00a0", "").Replace(" ", "");
        var negativo = false;
        if (t.StartsWith('(') && t.EndsWith(')')) { negativo = true; t = t[1..^1]; }
        if (t.EndsWith('D') || t.EndsWith('d')) { negativo = true; t = t[..^1]; }      // "45,90 D" (débito)
        else if (t.EndsWith('C') || t.EndsWith('c')) t = t[..^1];                      // "45,90 C" (crédito)
        if (t.EndsWith('-')) { negativo = true; t = t[..^1]; }                         // "45,90-"
        if (t.StartsWith('-')) { negativo = !negativo; t = t[1..]; }
        else if (t.StartsWith('+')) t = t[1..];

        var virgula = t.LastIndexOf(',');
        var ponto = t.LastIndexOf('.');
        if (virgula >= 0 && ponto >= 0)
            t = virgula > ponto ? t.Replace(".", "").Replace(',', '.') : t.Replace(",", "");
        else if (virgula >= 0)
            t = t.Replace(',', '.');
        else if (ponto >= 0 && MilharComPonto().IsMatch(t))
            t = t.Replace(".", "");

        return decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? (negativo ? -v : v) : null;
    }

    public static DateTime? Data(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        var t = texto.Trim();
        if (DateTime.TryParseExact(t, FormatosDeData, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return d.Date;
        if (DateTime.TryParse(t, CultureInfo.GetCultureInfo("pt-BR"), DateTimeStyles.None, out d)) return d.Date;
        return null;
    }

    /// <summary>UTF-8 (com ou sem BOM); se não for UTF-8 válido, Latin-1 (comum em bancos brasileiros).</summary>
    public static string Texto(byte[] bytes)
    {
        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes).TrimStart('\uFEFF');
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes);
        }
    }

    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")]
    private static partial Regex MilharComPonto();
}
