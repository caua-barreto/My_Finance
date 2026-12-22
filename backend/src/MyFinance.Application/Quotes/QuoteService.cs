// =====================================================================
// QUOTE SERVICE (serviço de cotações)
//
// O QUE FAZ: entrega o preço atual de um ticker, já convertido para reais.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: PortfolioService, QuoteEndpoints
//
// FLUXO:
//   pedido ─► cache (30 min) ─► fontes em ordem (brapi, depois Yahoo) ─► reais
//                                     │ todas falharam
//                                     ▼
//                         último preço guardado (IsStale = true)
//
// - Pedidos iguais ao mesmo tempo esperam a mesma chamada.
// - Preços em outra moeda são convertidos pela cotação da própria moeda (USD → USDBRL=X).
// - Logs: só ticker e fonte, nunca quantidades ou valores da carteira.
// =====================================================================

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using MyFinance.Application.Common;
using MyFinance.Domain.Investments;

namespace MyFinance.Application.Quotes;

public class QuoteService(
    IEnumerable<IQuoteSource> sources,
    IMemoryCache cache,
    IOptionsMonitor<QuoteOptions> options,
    ILogger<QuoteService> log)
{
    private readonly InFlightCalls<Quote?> _inFlight = new();
    private readonly IQuoteSource[] _sources = sources.ToArray();

    public async Task<Quote?> GetAsync(string ticker, CancellationToken ct)
    {
        var t = TickerRules.Normalize(ticker);
        if (t.Length == 0) return null;
        if (cache.TryGetValue(CurrentKey(t), out Quote? cached)) return cached;

        // Sem o token de quem pediu: se ele desistir, a busca termina e fica no cache para o próximo.
        return await _inFlight
            .GetOrStart(CurrentKey(t), () => FetchFromSourcesAsync(t))
            .WaitAsync(ct);
    }

    /// <summary>Várias de uma vez, em paralelo (a brapi já se limita a uma chamada por vez).</summary>
    public async Task<List<Quote>> GetManyAsync(IEnumerable<string> tickers, CancellationToken ct)
    {
        var distinct = tickers.Select(TickerRules.Normalize).Where(t => t.Length > 0).Distinct().ToList();
        var results = await Task.WhenAll(distinct.Select(t => GetAsync(t, ct)));
        return results.OfType<Quote>().ToList();
    }

    private async Task<Quote?> FetchFromSourcesAsync(string t)
    {
        var o = options.CurrentValue;
        foreach (var source in _sources)
        {
            if (!source.Supports(t)) continue;
            try
            {
                var quote = await source.FetchAsync(t, CancellationToken.None);
                if (quote is null) continue;

                quote = await ConvertToReaisAsync(quote);
                if (o.CacheMinutes > 0)
                    cache.Set(CurrentKey(t), quote, TimeSpan.FromMinutes(o.CacheMinutes));
                if (o.LastPriceRetentionDays > 0)
                    cache.Set(LastKnownKey(t), quote, TimeSpan.FromDays(o.LastPriceRetentionDays));
                log.LogInformation("Cotação de {Ticker} via {Fonte}.", t, source.Name);
                return quote;
            }
            catch (QuoteSourceUnavailableException ex)
            {
                log.LogWarning("Cotação de {Ticker}: {Fonte} falhou ({Motivo}). Tentando a próxima fonte.", t, source.Name, ex.Message);
            }
        }

        if (cache.TryGetValue(LastKnownKey(t), out Quote? last) && last is not null)
        {
            log.LogWarning("Cotação de {Ticker}: todas as fontes falharam. Usando o último preço guardado.", t);
            return last with { IsStale = true };
        }
        log.LogWarning("Cotação de {Ticker}: nenhuma fonte encontrou o ativo.", t);
        return null;
    }

    private async Task<Quote> ConvertToReaisAsync(Quote c)
    {
        if (c.Currency.Equals("BRL", StringComparison.OrdinalIgnoreCase))
            return c with { PriceInReais = c.Price };

        // A moeda vira um ticker (USD → USDBRL=X no Yahoo) e passa pelo mesmo cache.
        var exchangeRate = await GetAsync(c.Currency, CancellationToken.None);
        return exchangeRate?.PriceInReais is { } rate && exchangeRate.Currency.Equals("BRL", StringComparison.OrdinalIgnoreCase)
            ? c with { PriceInReais = Math.Round(c.Price * rate, 4) }
            : c; // sem câmbio: PriceInReais fica nulo e a carteira avisa
    }

    private static string CurrentKey(string t) => $"cotacao:{t}";
    private static string LastKnownKey(string t) => $"ultima:{t}";
}
