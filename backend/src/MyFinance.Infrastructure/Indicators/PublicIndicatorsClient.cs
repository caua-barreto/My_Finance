// =====================================================================
// PUBLIC INDICATORS CLIENT (indicadores econômicos em APIs públicas)
//
// O QUE FAZ: busca dólar, Selic, IPCA e IGP-M (12 meses).
// CAMADA:    Infrastructure (fala com o mundo de fora).
// USADO POR: IndicatorEndpoints, por IEconomicIndicators
//
// FLUXO:
//   GET /api/indicadores ─► cache (6 h) ─► fontes públicas, em paralelo
//                                         ├─ AwesomeAPI (dólar)
//                                         └─ Banco Central, SGS (Selic, IPCA, IGP-M)
//
// Cada fonte é independente: se uma cair, as outras continuam e a que caiu
// devolve o último valor válido (ou null, se nunca respondeu). Nada aqui
// derruba a rota.
// =====================================================================

using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using MyFinance.Application.Indicators;
using MyFinance.Application.Indicators.Dtos;

namespace MyFinance.Infrastructure.Indicators;

public class PublicIndicatorsClient(HttpClient http, IMemoryCache cache, ILogger<PublicIndicatorsClient> log) : IEconomicIndicators
{
    public static readonly TimeSpan CacheDuration = TimeSpan.FromHours(6);
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    private const string DollarUrl = "https://economia.awesomeapi.com.br/last/USD-BRL";

    // Banco Central, SGS: só os pontos necessários, nunca a série inteira.
    private const string CentralBankSeriesUrl = "https://api.bcb.gov.br/dados/serie/bcdata.sgs.{0}/dados/ultimos/{1}?formato=json";
    public const int SelicSeries = 432;      // meta da Selic, % ao ano
    public const int Ipca12MonthsSeries = 13522;  // IPCA acumulado em 12 meses, % (pronto)
    public const int IgpmMonthlySeries = 189; // IGP-M do mês, %: os 12 últimos são compostos

    public async Task<IndicatorsResponse> GetAsync(CancellationToken ct = default)
    {
        // as quatro buscas começam juntas; nenhuma espera a outra
        var dollar = GetValueAsync("dolar", FetchDollarAsync, ct);
        var selic = GetValueAsync("selic", c => FetchLatestAsync(SelicSeries, c), ct);
        var ipca = GetValueAsync("ipca12m", c => FetchLatestAsync(Ipca12MonthsSeries, c), ct);
        var igpm = GetValueAsync("igpm12m", FetchIgpm12MonthsAsync, ct);
        await Task.WhenAll(dollar, selic, ipca, igpm);
        return new(await dollar, await selic, await ipca, await igpm);
    }

    /// <summary>
    /// Valor do cache, ou da fonte (com limite de tempo). Se a fonte falhar,
    /// devolve o último valor válido; se nunca houve um, null.
    /// </summary>
    private async Task<decimal?> GetValueAsync(string name, Func<CancellationToken, Task<decimal>> fetch, CancellationToken ct)
    {
        if (cache.TryGetValue($"indicador:{name}", out decimal cached)) return cached;
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limit.CancelAfter(RequestTimeout);
            var value = await fetch(limit.Token);
            cache.Set($"indicador:{name}", value, CacheDuration);
            cache.Set($"indicador:reserva:{name}", value); // sem prazo: só usado quando a fonte cai
            return value;
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            var hasFallback = cache.TryGetValue($"indicador:reserva:{name}", out decimal fallback);
            log.LogWarning("Indicador {Nome} indisponível ({Erro}); {Saida}",
                name, e.GetType().Name, hasFallback ? "usando o último valor válido" : "sem valor anterior");
            return hasFallback ? fallback : null;
        }
    }

    private async Task<decimal> FetchDollarAsync(CancellationToken ct)
    {
        var response = await http.GetFromJsonAsync<DollarResponse>(DollarUrl, ct);
        return decimal.Parse(response!.Usdbrl.Bid, CultureInfo.InvariantCulture);
    }

    private async Task<decimal> FetchLatestAsync(int series, CancellationToken ct) =>
        (await FetchSeriesAsync(series, 1, ct))[^1];

    /// <summary>IGP-M em 12 meses: (1 + r₁/100) × … × (1 + r₁₂/100) − 1, em %.</summary>
    private async Task<decimal> FetchIgpm12MonthsAsync(CancellationToken ct)
    {
        var months = await FetchSeriesAsync(IgpmMonthlySeries, 12, ct);
        if (months.Count < 12) throw new InvalidDataException("A série do IGP-M veio com menos de 12 meses.");
        return Compound(months);
    }

    public static decimal Compound(IEnumerable<decimal> monthlyRates) =>
        Math.Round((monthlyRates.Aggregate(1m, (acc, r) => acc * (1 + r / 100)) - 1) * 100, 2);

    private async Task<List<decimal>> FetchSeriesAsync(int series, int points, CancellationToken ct)
    {
        var url = string.Format(CultureInfo.InvariantCulture, CentralBankSeriesUrl, series, points);
        var items = await http.GetFromJsonAsync<List<CentralBankEntry>>(url, ct);
        if (items is null || items.Count == 0) throw new InvalidDataException($"A série {series} veio vazia.");
        return items.Select(i => decimal.Parse(i.Value, CultureInfo.InvariantCulture)).ToList();
    }

    // formato das respostas das APIs externas
    private record DollarQuote(string Bid);
    private record DollarResponse(DollarQuote Usdbrl);
    private record CentralBankEntry([property: JsonPropertyName("data")] string Date, [property: JsonPropertyName("valor")] string Value);
}
