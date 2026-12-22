// =====================================================================
// BRAPI QUOTE SOURCE (brapi: fonte principal para a B3)
//
// CAMADA:    Infrastructure (fala com o mundo de fora).
// USADO POR: QuoteService, por IQuoteSource
//
// GET {BaseUrlBrapi}/api/v2/stocks/quote?symbols=PETR4
//   cabeçalho Authorization: Bearer <token>   (nunca na URL)
//
// Plano grátis: 1 ativo por requisição, 1 requisição por vez, 1.000 por mês.
// Por isso:
//   - um semáforo deixa passar uma chamada por vez;
//   - a fonte lê RateLimit-Remaining e, perto do fim da cota (ou num 429/402/403),
//     fica pausada e o serviço usa o Yahoo.
// Singleton: o estado da pausa precisa valer para todas as requisições.
// =====================================================================

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MyFinance.Application.Quotes;
using MyFinance.Domain.Investments;

namespace MyFinance.Infrastructure.Quotes;

public class BrapiQuoteSource(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<QuoteOptions> options,
    TimeProvider clock,
    ILogger<BrapiQuoteSource> log) : IQuoteSource
{
    public const string ClientName = "brapi";

    private readonly SemaphoreSlim _oneAtATime = new(1, 1);
    private DateTimeOffset _pausedUntil = DateTimeOffset.MinValue;

    public string Name => "brapi";

    /// <summary>Até quando a brapi fica de fora (cota no fim ou limite atingido).</summary>
    public DateTimeOffset PausedUntil => _pausedUntil;

    public bool Supports(string ticker) =>
        TickerRules.IsB3(ticker)
        && !string.IsNullOrWhiteSpace(options.CurrentValue.BrapiToken)
        && clock.GetUtcNow() >= _pausedUntil;

    public async Task<Quote?> FetchAsync(string ticker, CancellationToken ct)
    {
        var o = options.CurrentValue;
        await _oneAtATime.WaitAsync(ct);
        try
        {
            // Pode ter sido pausada enquanto este pedido esperava a vez.
            if (clock.GetUtcNow() < _pausedUntil)
                throw new QuoteSourceUnavailableException("brapi pausada (cota).");

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(o.TimeoutSeconds));

            var url = $"{o.BaseUrlBrapi.TrimEnd('/')}/api/v2/stocks/quote?symbols={Uri.EscapeDataString(ticker)}";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", o.BrapiToken);

            HttpResponseMessage response;
            try
            {
                response = await httpClientFactory.CreateClient(ClientName).SendAsync(request, timeout.Token);
            }
            catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
            {
                throw new QuoteSourceUnavailableException("brapi não respondeu.", ex);
            }

            using (response)
            {
                if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.PaymentRequired or HttpStatusCode.Forbidden)
                {
                    Pause(response, TimeSpan.FromHours(1));
                    throw new QuoteSourceUnavailableException($"brapi recusou ({(int)response.StatusCode}).");
                }
                if (response.StatusCode == HttpStatusCode.NotFound) return null;
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    Pause(response, TimeSpan.FromHours(1));
                    throw new QuoteSourceUnavailableException("Token da brapi inválido (401). Confira Cotacoes:BrapiToken.");
                }
                if (!response.IsSuccessStatusCode)
                    throw new QuoteSourceUnavailableException($"brapi respondeu {(int)response.StatusCode}.");

                CheckQuota(response, o.BrapiMinimumReserve);

                var json = await response.Content.ReadAsStringAsync(timeout.Token);
                return Parse(json, ticker);
            }
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    /// <summary>Lê results[0].data da resposta v2.</summary>
    public static Quote? Parse(string json, string ticker)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
            return null;

        foreach (var r in results.EnumerateArray())
        {
            if (!r.TryGetProperty("data", out var d) || d.ValueKind != JsonValueKind.Object) continue;
            if (!d.TryGetProperty("regularMarketPrice", out var price) || price.ValueKind != JsonValueKind.Number) continue;

            DateTimeOffset? quotedAt = d.TryGetProperty("regularMarketTime", out var h) && h.ValueKind == JsonValueKind.String
                && DateTimeOffset.TryParse(h.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt)
                ? dt : null;

            return new Quote(
                Ticker: ticker,
                Name: TextProperty(d, "longName") ?? TextProperty(d, "shortName"),
                Price: price.GetDecimal(),
                Currency: TextProperty(d, "currency") ?? "BRL",
                PriceInReais: null,
                DayChangePercentage: d.TryGetProperty("regularMarketChangePercent", out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : null,
                QuotedAt: quotedAt,
                Source: "brapi");
        }
        return null;
    }

    private static string? TextProperty(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    /// <summary>
    /// Perto do fim da cota, pausa a brapi até a renovação. O limite usado é o menor entre
    /// ReservaMinimaBrapi e 10% do total: assim uma janela curta (20 por minuto) não pausa à toa.
    /// </summary>
    private void CheckQuota(HttpResponseMessage response, int reserve)
    {
        var remaining = NumberHeader(response, "RateLimit-Remaining") ?? NumberHeader(response, "X-RateLimit-Remaining");
        if (remaining is null) return;
        var total = NumberHeader(response, "RateLimit-Limit") ?? NumberHeader(response, "X-RateLimit-Limit");
        var limit = total is { } t ? Math.Min(reserve, t / 10) : reserve;
        if (remaining <= limit)
        {
            Pause(response, TimeSpan.FromHours(1));
            log.LogWarning("Cota da brapi quase no fim ({Restante} restantes). Usando o Yahoo até {Ate:u}.", remaining, _pausedUntil);
        }
    }

    private void Pause(HttpResponseMessage response, TimeSpan fallback)
    {
        TimeSpan delay = fallback;
        if (response.Headers.RetryAfter?.Delta is { } delta) delay = delta;
        else if (NumberHeader(response, "RateLimit-Reset") is { } seconds && seconds > 0) delay = TimeSpan.FromSeconds(Math.Min(seconds, 31L * 24 * 3600));
        _pausedUntil = clock.GetUtcNow() + delay;
    }

    private static long? NumberHeader(HttpResponseMessage r, string header) =>
        r.Headers.TryGetValues(header, out var values)
        && long.TryParse(values.FirstOrDefault(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : null;
}
