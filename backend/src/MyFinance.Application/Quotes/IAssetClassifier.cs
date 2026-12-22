namespace MyFinance.Application.Quotes;

/// <summary>Descobre a classe de um ativo (Ações, Fundos imobiliários, ETFs...).</summary>
public interface IClassificadorDeAtivos
{
    Task<string> ClasseAsync(string ticker, CancellationToken ct);
}
