// =====================================================================
// I ECONOMIC INDICATORS (contrato: de onde vêm os indicadores)
//
// O QUE FAZ: entrega dólar, Selic, IPCA e IGP-M.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: IndicatorEndpoints. Implementado por PublicIndicatorsClient
// =====================================================================

using MyFinance.Application.Indicators.Dtos;

namespace MyFinance.Application.Indicators;

/// <summary>Dólar, Selic, IPCA e IGP-M, venham de onde vierem.</summary>
public interface IEconomicIndicators
{
    Task<IndicatorsResponse> GetAsync(CancellationToken ct = default);
}
