// =====================================================================
// BRAZILIAN TEXT PARSER (leitor de valores e datas brasileiros)
//
// O QUE FAZ: transforma "R$ 1.234,56" em número e "03/12/2026" em data.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: leitores de extrato, AiStatementExtractor, ChatToolExecutor
// =====================================================================

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MyFinance.Application.Common;

public static partial class BrazilianTextParser
{
    private static readonly string[] DateFormats =
    [
        "dd/MM/yyyy", "d/M/yyyy", "dd/MM/yy", "d/M/yy", "yyyy-MM-dd", "dd-MM-yyyy", "dd.MM.yyyy",
        "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm:ss", "dd/MM/yyyy HH:mm", "dd/MM/yyyy HH:mm:ss", "yyyyMMdd",
    ];

    /// <summary>"1.234,56", "-45,90", "R$ 1.234,56", "1234.56", "(45,90)", "45,90 D" → decimal.</summary>
    public static decimal? ParseAmount(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var t = text.Trim().Replace("R$", "", StringComparison.OrdinalIgnoreCase).Replace("\u00a0", "").Replace(" ", "");
        var isNegative = false;
        if (t.StartsWith('(') && t.EndsWith(')')) { isNegative = true; t = t[1..^1]; }
        if (t.EndsWith('D') || t.EndsWith('d')) { isNegative = true; t = t[..^1]; }      // "45,90 D" (débito)
        else if (t.EndsWith('C') || t.EndsWith('c')) t = t[..^1];                      // "45,90 C" (crédito)
        if (t.EndsWith('-')) { isNegative = true; t = t[..^1]; }                         // "45,90-"
        if (t.StartsWith('-')) { isNegative = !isNegative; t = t[1..]; }
        else if (t.StartsWith('+')) t = t[1..];

        var comma = t.LastIndexOf(',');
        var dot = t.LastIndexOf('.');
        if (comma >= 0 && dot >= 0)
            t = comma > dot ? t.Replace(".", "").Replace(',', '.') : t.Replace(",", "");
        else if (comma >= 0)
            t = t.Replace(',', '.');
        else if (dot >= 0 && DotThousands().IsMatch(t))
            t = t.Replace(".", "");

        return decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? (isNegative ? -v : v) : null;
    }

    public static DateTime? ParseDate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var t = text.Trim();
        if (DateTime.TryParseExact(t, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return d.Date;
        if (DateTime.TryParse(t, CultureInfo.GetCultureInfo("pt-BR"), DateTimeStyles.None, out d)) return d.Date;
        return null;
    }

    /// <summary>UTF-8 (com ou sem BOM); se não for UTF-8 válido, Latin-1 (comum em bancos brasileiros).</summary>
    public static string DecodeText(byte[] bytes)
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
    private static partial Regex DotThousands();
}
