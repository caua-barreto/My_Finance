// =====================================================================
// INDICATORS RESPONSE (resposta de GET /api/indicadores)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: IEconomicIndicators, IndicatorEndpoints
// =====================================================================

using System.Text.Json.Serialization;

namespace MyFinance.Application.Indicators.Dtos;

/// <summary>Cada campo é null quando a fonte falhou e não há valor anterior. IPCA e IGP-M: acumulado em 12 meses (%).</summary>
public record IndicatorsResponse(
    [property: JsonPropertyName("dolar")] decimal? Dollar,
    decimal? Selic,
    decimal? Ipca,
    decimal? Igpm);
