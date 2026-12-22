namespace MyFinance.Application.Quotes;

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
