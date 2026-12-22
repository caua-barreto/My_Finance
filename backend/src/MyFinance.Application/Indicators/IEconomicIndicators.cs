using MyFinance.Application.Indicators.Dtos;

namespace MyFinance.Application.Indicators;

/// <summary>Dólar, Selic, IPCA e IGP-M, venham de onde vierem.</summary>
public interface IEconomicIndicators
{
    Task<IndicatorsResponse> BuscarAsync(CancellationToken ct = default);
}
