using System.Text.RegularExpressions;

namespace MyFinance.Domain.Investments;

/// <summary>Regras sobre tickers, num lugar só.</summary>
public static partial class Tickers
{
    private static readonly HashSet<string> Moedas = ["USD", "EUR", "GBP", "JPY", "CHF", "CAD", "AUD", "ARS"];

    public static string Normalizar(string ticker) => ticker.Trim().ToUpperInvariant();

    /// <summary>Ações, FIIs, ETFs, units e BDRs da B3: 4 letras, 1 ou 2 números e, às vezes, F (fracionário).</summary>
    public static bool EhB3(string ticker) => PadraoB3().IsMatch(ticker);

    public static bool EhMoeda(string ticker) => Moedas.Contains(ticker);

    [GeneratedRegex(@"^[A-Z]{4}\d{1,2}F?$")]
    private static partial Regex PadraoB3();
}
