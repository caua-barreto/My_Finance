// =====================================================================
// BRAPI (fonte principal para a B3)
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

public class BrapiFonte(
    IHttpClientFactory fabrica,
    IOptionsMonitor<CotacoesOpcoes> opcoes,
    TimeProvider relogio,
    ILogger<BrapiFonte> log) : IFonteDeCotacao
{
    public const string Cliente = "brapi";

    private readonly SemaphoreSlim _umPorVez = new(1, 1);
    private DateTimeOffset _pausadaAte = DateTimeOffset.MinValue;

    public string Nome => "brapi";

    /// <summary>Até quando a brapi fica de fora (cota no fim ou limite atingido).</summary>
    public DateTimeOffset PausadaAte => _pausadaAte;

    public bool Atende(string ticker) =>
        Tickers.EhB3(ticker)
        && !string.IsNullOrWhiteSpace(opcoes.CurrentValue.BrapiToken)
        && relogio.GetUtcNow() >= _pausadaAte;

    public async Task<Cotacao?> BuscarAsync(string ticker, CancellationToken ct)
    {
        var o = opcoes.CurrentValue;
        await _umPorVez.WaitAsync(ct);
        try
        {
            // Pode ter sido pausada enquanto este pedido esperava a vez.
            if (relogio.GetUtcNow() < _pausadaAte)
                throw new FonteIndisponivelException("brapi pausada (cota).");

            using var tempo = CancellationTokenSource.CreateLinkedTokenSource(ct);
            tempo.CancelAfter(TimeSpan.FromSeconds(o.TimeoutSegundos));

            var url = $"{o.BaseUrlBrapi.TrimEnd('/')}/api/v2/stocks/quote?symbols={Uri.EscapeDataString(ticker)}";
            using var pedido = new HttpRequestMessage(HttpMethod.Get, url);
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", o.BrapiToken);

            HttpResponseMessage resposta;
            try
            {
                resposta = await fabrica.CreateClient(Cliente).SendAsync(pedido, tempo.Token);
            }
            catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
            {
                throw new FonteIndisponivelException("brapi não respondeu.", ex);
            }

            using (resposta)
            {
                if (resposta.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.PaymentRequired or HttpStatusCode.Forbidden)
                {
                    Pausar(resposta, TimeSpan.FromHours(1));
                    throw new FonteIndisponivelException($"brapi recusou ({(int)resposta.StatusCode}).");
                }
                if (resposta.StatusCode == HttpStatusCode.NotFound) return null;
                if (resposta.StatusCode == HttpStatusCode.Unauthorized)
                {
                    Pausar(resposta, TimeSpan.FromHours(1));
                    throw new FonteIndisponivelException("Token da brapi inválido (401). Confira Cotacoes:BrapiToken.");
                }
                if (!resposta.IsSuccessStatusCode)
                    throw new FonteIndisponivelException($"brapi respondeu {(int)resposta.StatusCode}.");

                VerificarCota(resposta, o.ReservaMinimaBrapi);

                var json = await resposta.Content.ReadAsStringAsync(tempo.Token);
                return Ler(json, ticker);
            }
        }
        finally
        {
            _umPorVez.Release();
        }
    }

    /// <summary>Lê results[0].data da resposta v2.</summary>
    public static Cotacao? Ler(string json, string ticker)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("results", out var resultados) || resultados.GetArrayLength() == 0)
            return null;

        foreach (var r in resultados.EnumerateArray())
        {
            if (!r.TryGetProperty("data", out var d) || d.ValueKind != JsonValueKind.Object) continue;
            if (!d.TryGetProperty("regularMarketPrice", out var preco) || preco.ValueKind != JsonValueKind.Number) continue;

            DateTimeOffset? horario = d.TryGetProperty("regularMarketTime", out var h) && h.ValueKind == JsonValueKind.String
                && DateTimeOffset.TryParse(h.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt)
                ? dt : null;

            return new Cotacao(
                Ticker: ticker,
                Nome: Texto(d, "longName") ?? Texto(d, "shortName"),
                Preco: preco.GetDecimal(),
                Moeda: Texto(d, "currency") ?? "BRL",
                PrecoEmReais: null,
                VariacaoDiaPercentual: d.TryGetProperty("regularMarketChangePercent", out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : null,
                Horario: horario,
                Fonte: "brapi");
        }
        return null;
    }

    private static string? Texto(JsonElement e, string nome) =>
        e.TryGetProperty(nome, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    /// <summary>
    /// Perto do fim da cota, pausa a brapi até a renovação. O limite usado é o menor entre
    /// ReservaMinimaBrapi e 10% do total: assim uma janela curta (20 por minuto) não pausa à toa.
    /// </summary>
    private void VerificarCota(HttpResponseMessage resposta, int reserva)
    {
        var restante = Numero(resposta, "RateLimit-Remaining") ?? Numero(resposta, "X-RateLimit-Remaining");
        if (restante is null) return;
        var total = Numero(resposta, "RateLimit-Limit") ?? Numero(resposta, "X-RateLimit-Limit");
        var limite = total is { } t ? Math.Min(reserva, t / 10) : reserva;
        if (restante <= limite)
        {
            Pausar(resposta, TimeSpan.FromHours(1));
            log.LogWarning("Cota da brapi quase no fim ({Restante} restantes). Usando o Yahoo até {Ate:u}.", restante, _pausadaAte);
        }
    }

    private void Pausar(HttpResponseMessage resposta, TimeSpan padrao)
    {
        TimeSpan espera = padrao;
        if (resposta.Headers.RetryAfter?.Delta is { } delta) espera = delta;
        else if (Numero(resposta, "RateLimit-Reset") is { } segundos && segundos > 0) espera = TimeSpan.FromSeconds(Math.Min(segundos, 31L * 24 * 3600));
        _pausadaAte = relogio.GetUtcNow() + espera;
    }

    private static long? Numero(HttpResponseMessage r, string cabecalho) =>
        r.Headers.TryGetValues(cabecalho, out var valores)
        && long.TryParse(valores.FirstOrDefault(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : null;
}
