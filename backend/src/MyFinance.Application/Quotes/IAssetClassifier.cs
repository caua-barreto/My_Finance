// =====================================================================
// I ASSET CLASSIFIER (contrato: descobre a classe de um ativo)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: PortfolioService. Implementado por BrapiAssetClassifier
// =====================================================================

namespace MyFinance.Application.Quotes;

/// <summary>Descobre a classe de um ativo (Ações, Fundos imobiliários, ETFs...).</summary>
public interface IAssetClassifier
{
    Task<string> GetClassAsync(string ticker, CancellationToken ct);
}
