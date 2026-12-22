// =====================================================================
// I QUOTE SOURCE (contrato: uma fonte de preços)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: QuoteService. Implementado por BrapiQuoteSource e YahooQuoteSource
//
// Para cobrir outra classe de ativo, crie outra classe que implemente esta interface
// e registre no DependencyInjection da Infrastructure.
// =====================================================================

namespace MyFinance.Application.Quotes;

/// <summary>Uma fonte de preços (brapi, Yahoo...). Para cobrir outra classe de ativo, crie outra classe.</summary>
public interface IQuoteSource
{
    string Name { get; }

    /// <summary>Esta fonte cuida deste ticker agora? (considera também se ela está disponível)</summary>
    bool Supports(string ticker);

    /// <summary>null quando a fonte não conhece o ticker; lança QuoteSourceUnavailableException quando ela falha.</summary>
    Task<Quote?> FetchAsync(string ticker, CancellationToken ct);
}

public class QuoteSourceUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
