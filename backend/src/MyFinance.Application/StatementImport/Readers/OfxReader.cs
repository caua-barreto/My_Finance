// =====================================================================
// OFX READER (leitor de OFX)
//
// O QUE FAZ: lê o "extrato para Money/Quicken" dos bancos, sem IA: resultado exato.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: StatementImportService
//
// Cada lançamento é um bloco <STMTTRN>:
//   TRNAMT   = valor com sinal
//   DTPOSTED = data (AAAAMMDD...)
//   MEMO/NAME = descrição
// =====================================================================

using System.Globalization;
using System.Text.RegularExpressions;
using MyFinance.Application.Common;

namespace MyFinance.Application.StatementImport.Readers;

public static partial class OfxReader
{
    public static StatementReadResult Read(byte[] bytes)
    {
        var text = BrazilianTextParser.DecodeText(bytes);
        var entries = new List<ParsedEntry>();
        var warnings = new List<string>();

        foreach (Match block in TransactionBlock().Matches(text))
        {
            var body = block.Groups[1].Value;
            var date = Field(body, "DTPOSTED") is { Length: >= 8 } d ? BrazilianTextParser.ParseDate(d[..8]) : null;
            var amount = ParseOfxAmount(Field(body, "TRNAMT"));
            var description = Field(body, "MEMO") ?? Field(body, "NAME") ?? "Sem descrição";
            if (date is null || amount is null or 0)
            {
                warnings.Add($"Um lançamento do OFX foi ignorado por falta de data ou valor ({description}).");
                continue;
            }
            entries.Add(new(date.Value, amount.Value, description.Trim()));
        }

        if (entries.Count == 0 && !text.Contains("<OFX>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidFileException("Este arquivo não parece um OFX válido.");
        return new(entries, warnings, "ofx");
    }

    /// <summary>Valor de uma tag; no OFX 1.x as tags simples não têm fechamento.</summary>
    private static string? Field(string body, string tag)
    {
        var m = Regex.Match(body, $@"<{tag}>([^<\r\n]+)", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    [GeneratedRegex(@"<STMTTRN>(.*?)(?:</STMTTRN>|(?=<STMTTRN>)|(?=</BANKTRANLIST>))", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex TransactionBlock();

    /// <summary>
    /// O padrão OFX usa ponto decimal sem milhar ("-45.500" = -45,50). Alguns bancos
    /// mandam vírgula decimal ("-45,50"). Só formatos com milhar ("1.234,56") caem
    /// no BrazilianTextParser.ParseAmount, que entende o jeito brasileiro.
    /// </summary>
    private static decimal? ParseOfxAmount(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var text = raw.Trim();
        var simple = text.Count(c => c is '.' or ',') <= 1 ? text.Replace(',', '.') : null;
        return simple is not null && decimal.TryParse(simple, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v)
            ? v
            : BrazilianTextParser.ParseAmount(text);
    }
}
