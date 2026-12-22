namespace MyFinance.Application.Indicators.Dtos;

/// <summary>Cada campo é null quando a fonte falhou e não há valor anterior. IPCA e IGP-M: acumulado em 12 meses (%).</summary>
public record IndicatorsResponse(decimal? Dolar, decimal? Selic, decimal? Ipca, decimal? Igpm);
