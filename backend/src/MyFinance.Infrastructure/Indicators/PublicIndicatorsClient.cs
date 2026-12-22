// =====================================================================
// INDICADORES ECONÔMICOS: dólar, Selic, IPCA e IGP-M (12 meses).
//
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
using Microsoft.Extensions.Caching.Memory;
using MyFinance.Application.Indicators;
using MyFinance.Application.Indicators.Dtos;

namespace MyFinance.Infrastructure.Indicators;

public class PublicIndicatorsClient(HttpClient http, IMemoryCache cache, ILogger<PublicIndicatorsClient> log) : IEconomicIndicators
{
    public static readonly TimeSpan Validade = TimeSpan.FromHours(6);
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(10);

    private const string ROTA_DOLAR = "https://economia.awesomeapi.com.br/last/USD-BRL";

    // Banco Central, SGS: só os pontos necessários, nunca a série inteira.
    private const string SGS = "https://api.bcb.gov.br/dados/serie/bcdata.sgs.{0}/dados/ultimos/{1}?formato=json";
    public const int SerieSelic = 432;      // meta da Selic, % ao ano
    public const int SerieIpca12m = 13522;  // IPCA acumulado em 12 meses, % (pronto)
    public const int SerieIgpmMensal = 189; // IGP-M do mês, %: os 12 últimos são compostos

    public async Task<IndicatorsResponse> BuscarAsync(CancellationToken ct = default)
    {
        // as quatro buscas começam juntas; nenhuma espera a outra
        var dolar = Valor("dolar", BuscarDolarAsync, ct);
        var selic = Valor("selic", c => UltimoDaSerieAsync(SerieSelic, c), ct);
        var ipca = Valor("ipca12m", c => UltimoDaSerieAsync(SerieIpca12m, c), ct);
        var igpm = Valor("igpm12m", BuscarIgpm12mAsync, ct);
        await Task.WhenAll(dolar, selic, ipca, igpm);
        return new(await dolar, await selic, await ipca, await igpm);
    }

    /// <summary>
    /// Valor do cache, ou da fonte (com limite de tempo). Se a fonte falhar,
    /// devolve o último valor válido; se nunca houve um, null.
    /// </summary>
    private async Task<decimal?> Valor(string nome, Func<CancellationToken, Task<decimal>> buscar, CancellationToken ct)
    {
        if (cache.TryGetValue($"indicador:{nome}", out decimal guardado)) return guardado;
        try
        {
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limite.CancelAfter(Limite);
            var valor = await buscar(limite.Token);
            cache.Set($"indicador:{nome}", valor, Validade);
            cache.Set($"indicador:reserva:{nome}", valor); // sem prazo: só usado quando a fonte cai
            return valor;
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            var temReserva = cache.TryGetValue($"indicador:reserva:{nome}", out decimal reserva);
            log.LogWarning("Indicador {Nome} indisponível ({Erro}); {Saida}",
                nome, e.GetType().Name, temReserva ? "usando o último valor válido" : "sem valor anterior");
            return temReserva ? reserva : null;
        }
    }

    private async Task<decimal> BuscarDolarAsync(CancellationToken ct)
    {
        var resposta = await http.GetFromJsonAsync<RespostaDolar>(ROTA_DOLAR, ct);
        return decimal.Parse(resposta!.Usdbrl.Bid, CultureInfo.InvariantCulture);
    }

    private async Task<decimal> UltimoDaSerieAsync(int serie, CancellationToken ct) =>
        (await SerieAsync(serie, 1, ct))[^1];

    /// <summary>IGP-M em 12 meses: (1 + r₁/100) × … × (1 + r₁₂/100) − 1, em %.</summary>
    private async Task<decimal> BuscarIgpm12mAsync(CancellationToken ct)
    {
        var meses = await SerieAsync(SerieIgpmMensal, 12, ct);
        if (meses.Count < 12) throw new InvalidDataException("A série do IGP-M veio com menos de 12 meses.");
        return Compor(meses);
    }

    public static decimal Compor(IEnumerable<decimal> taxasMensais) =>
        Math.Round((taxasMensais.Aggregate(1m, (acc, r) => acc * (1 + r / 100)) - 1) * 100, 2);

    private async Task<List<decimal>> SerieAsync(int serie, int pontos, CancellationToken ct)
    {
        var url = string.Format(CultureInfo.InvariantCulture, SGS, serie, pontos);
        var itens = await http.GetFromJsonAsync<List<ItemBcb>>(url, ct);
        if (itens is null || itens.Count == 0) throw new InvalidDataException($"A série {serie} veio vazia.");
        return itens.Select(i => decimal.Parse(i.Valor, CultureInfo.InvariantCulture)).ToList();
    }

    // formato das respostas das APIs externas
    private record CotacaoDolar(string Bid);
    private record RespostaDolar(CotacaoDolar Usdbrl);
    private record ItemBcb(string Data, string Valor);
}
