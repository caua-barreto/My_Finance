// =====================================================================
// COTAÇÃO: o preço de um ativo, de onde veio e se ainda vale.
// =====================================================================

using System.ComponentModel;
using System.Text.RegularExpressions;

namespace MyFinance.API.Cotacoes;

public record Cotacao(
    [property: Description("Ticker como o usuário cadastrou (PETR4, AAPL, USD).")] string Ticker,
    [property: Description("Nome do ativo, quando a fonte informa.")] string? Nome,
    [property: Description("Preço na moeda original.")] decimal Preco,
    [property: Description("Moeda do preço (BRL, USD).")] string Moeda,
    [property: Description("Preço convertido para reais. Nulo se não deu para converter.")] decimal? PrecoEmReais,
    [property: Description("Variação no dia, em %.")] decimal? VariacaoDiaPercentual,
    [property: Description("Horário do último negócio, segundo a fonte.")] DateTimeOffset? Horario,
    [property: Description("De onde veio o preço: brapi ou yahoo.")] string Fonte,
    [property: Description("true quando todas as fontes falharam e este é o último preço guardado.")] bool Desatualizada = false);

/// <summary>Uma fonte de preços (brapi, Yahoo...). Para cobrir outra classe de ativo, crie outra classe.</summary>
public interface IFonteDeCotacao
{
    string Nome { get; }

    /// <summary>Esta fonte cuida deste ticker agora? (considera também se ela está disponível)</summary>
    bool Atende(string ticker);

    /// <summary>null quando a fonte não conhece o ticker; lança FonteIndisponivelException quando ela falha.</summary>
    Task<Cotacao?> BuscarAsync(string ticker, CancellationToken ct);
}

public class FonteIndisponivelException(string mensagem, Exception? interna = null) : Exception(mensagem, interna);

/// <summary>Regras sobre tickers, num lugar só.</summary>
public static partial class Tickers
{
    private static readonly HashSet<string> Moedas = ["USD", "EUR", "GBP", "JPY", "CHF", "CAD", "AUD", "ARS"];

    public static string Normalizar(string ticker) => ticker.Trim().ToUpperInvariant();

    /// <summary>Ações, FIIs, ETFs, units e BDRs da B3: 4 letras, 1 ou 2 números e, às vezes, F (fracionário).</summary>
    public static bool EhB3(string ticker) => PadraoB3().IsMatch(ticker);

    public static bool EhMoeda(string ticker) => Moedas.Contains(ticker);

    /// <summary>Como o Yahoo chama o ativo: WEGE3 → WEGE3.SA, USD → USDBRL=X, AAPL → AAPL.</summary>
    public static string SimboloYahoo(string ticker) =>
        EhB3(ticker) ? $"{ticker}.SA" :
        EhMoeda(ticker) ? $"{ticker}BRL=X" :
        ticker;

    [GeneratedRegex(@"^[A-Z]{4}\d{1,2}F?$")]
    private static partial Regex PadraoB3();
}
