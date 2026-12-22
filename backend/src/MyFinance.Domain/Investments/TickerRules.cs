// =====================================================================
// TICKER RULES (regras sobre tickers)
//
// O QUE FAZ: diz se um código é da B3 (PETR4), uma moeda (USD) ou outra coisa.
// CAMADA:    Domain (regra pura: não conhece banco, HTTP nem IA).
// USADO POR: cotações, chat e ProposalApplier
// =====================================================================

using System.Text.RegularExpressions;

namespace MyFinance.Domain.Investments;

/// <summary>Regras sobre tickers, num lugar só.</summary>
public static partial class TickerRules
{
    private static readonly HashSet<string> Currencies = ["USD", "EUR", "GBP", "JPY", "CHF", "CAD", "AUD", "ARS"];

    public static string Normalize(string ticker) => ticker.Trim().ToUpperInvariant();

    /// <summary>Ações, FIIs, ETFs, units e BDRs da B3: 4 letras, 1 ou 2 números e, às vezes, F (fracionário).</summary>
    public static bool IsB3(string ticker) => B3Pattern().IsMatch(ticker);

    public static bool IsCurrency(string ticker) => Currencies.Contains(ticker);

    [GeneratedRegex(@"^[A-Z]{4}\d{1,2}F?$")]
    private static partial Regex B3Pattern();
}
