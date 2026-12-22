// =====================================================================
// OFX (Open Financial Exchange): o "extrato para Money/Quicken" dos bancos.
// Cada lançamento é um bloco <STMTTRN> com TRNAMT (valor com sinal),
// DTPOSTED (AAAAMMDD...) e MEMO/NAME. Lido sem IA: resultado exato.
// =====================================================================

using System.Globalization;
using System.Text.RegularExpressions;
using MyFinance.Application.Common;

namespace MyFinance.Application.StatementImport.Readers;

public static partial class LeitorOfx
{
    public static ResultadoDaLeitura Ler(byte[] bytes)
    {
        var texto = Conversao.Texto(bytes);
        var lancamentos = new List<LancamentoLido>();
        var avisos = new List<string>();

        foreach (Match bloco in Bloco().Matches(texto))
        {
            var corpo = bloco.Groups[1].Value;
            var data = Campo(corpo, "DTPOSTED") is { Length: >= 8 } d ? Conversao.Data(d[..8]) : null;
            var valor = Valor(Campo(corpo, "TRNAMT"));
            var descricao = Campo(corpo, "MEMO") ?? Campo(corpo, "NAME") ?? "Sem descrição";
            if (data is null || valor is null or 0)
            {
                avisos.Add($"Um lançamento do OFX foi ignorado por falta de data ou valor ({descricao}).");
                continue;
            }
            lancamentos.Add(new(data.Value, valor.Value, descricao.Trim()));
        }

        if (lancamentos.Count == 0 && !texto.Contains("<OFX>", StringComparison.OrdinalIgnoreCase))
            throw new ArquivoInvalidoException("Este arquivo não parece um OFX válido.");
        return new(lancamentos, avisos, "ofx");
    }

    /// <summary>Valor de uma tag; no OFX 1.x as tags simples não têm fechamento.</summary>
    private static string? Campo(string corpo, string tag)
    {
        var m = Regex.Match(corpo, $@"<{tag}>([^<\r\n]+)", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    [GeneratedRegex(@"<STMTTRN>(.*?)(?:</STMTTRN>|(?=<STMTTRN>)|(?=</BANKTRANLIST>))", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Bloco();

    /// <summary>
    /// O padrão OFX usa ponto decimal sem milhar ("-45.500" = -45,50). Alguns bancos
    /// mandam vírgula decimal ("-45,50"). Só formatos com milhar ("1.234,56") caem
    /// no Conversao.Valor, que entende o jeito brasileiro.
    /// </summary>
    private static decimal? Valor(string? bruto)
    {
        if (string.IsNullOrWhiteSpace(bruto)) return null;
        var texto = bruto.Trim();
        var simples = texto.Count(c => c is '.' or ',') <= 1 ? texto.Replace(',', '.') : null;
        return simples is not null && decimal.TryParse(simples, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v)
            ? v
            : Conversao.Valor(texto);
    }
}
