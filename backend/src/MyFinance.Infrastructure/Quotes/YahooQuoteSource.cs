// =====================================================================
// YAHOO FINANCE (reserva da B3 e fonte de EUA e moedas)
//
// GET {BaseUrlYahoo}/v8/finance/chart/{símbolo}?range=1d&interval=1d
//   WEGE3 → WEGE3.SA   ·   USD → USDBRL=X   ·   AAPL → AAPL
//
// API não oficial: pode mudar sem aviso. Por isso é reserva, não a principal da B3.
// =====================================================================

using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MyFinance.Application.Quotes;
using MyFinance.Domain.Investments;

namespace MyFinance.Infrastructure.Quotes;

public class YahooFonte(IHttpClientFactory fabrica, IOptionsMonitor<CotacoesOpcoes> opcoes) : IFonteDeCotacao
{
    public const string Cliente = "yahoo";

    public string Nome => "yahoo";

    public bool Atende(string ticker) => !string.IsNullOrWhiteSpace(ticker);

    public async Task<Cotacao?> BuscarAsync(string ticker, CancellationToken ct)
    {
        var o = opcoes.CurrentValue;
        using var tempo = CancellationTokenSource.CreateLinkedTokenSource(ct);
        tempo.CancelAfter(TimeSpan.FromSeconds(o.TimeoutSegundos));

        var simbolo = Uri.EscapeDataString(SimboloYahoo(ticker));
        var url = $"{o.BaseUrlYahoo.TrimEnd('/')}/v8/finance/chart/{simbolo}?range=1d&interval=1d";

        HttpResponseMessage resposta;
        try
        {
            resposta = await fabrica.CreateClient(Cliente).GetAsync(url, tempo.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            throw new FonteIndisponivelException("Yahoo não respondeu.", ex);
        }

        using (resposta)
        {
            if (resposta.StatusCode == HttpStatusCode.NotFound) return null;
            if (!resposta.IsSuccessStatusCode)
                throw new FonteIndisponivelException($"Yahoo respondeu {(int)resposta.StatusCode}.");
            return Ler(await resposta.Content.ReadAsStringAsync(tempo.Token), ticker);
        }
    }

    /// <summary>Lê chart.result[0].meta.</summary>
    public static Cotacao? Ler(string json, string ticker)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("chart", out var chart)
            || !chart.TryGetProperty("result", out var resultado)
            || resultado.ValueKind != JsonValueKind.Array || resultado.GetArrayLength() == 0
            || !resultado[0].TryGetProperty("meta", out var m)
            || !m.TryGetProperty("regularMarketPrice", out var preco) || preco.ValueKind != JsonValueKind.Number)
            return null;

        var atual = preco.GetDecimal();
        decimal? variacao = m.TryGetProperty("chartPreviousClose", out var ant) && ant.ValueKind == JsonValueKind.Number && ant.GetDecimal() != 0
            ? Math.Round((atual / ant.GetDecimal() - 1) * 100, 2) : null;
        DateTimeOffset? horario = m.TryGetProperty("regularMarketTime", out var h) && h.ValueKind == JsonValueKind.Number
            ? DateTimeOffset.FromUnixTimeSeconds(h.GetInt64()) : null;

        return new Cotacao(
            Ticker: ticker,
            Nome: Texto(m, "longName") ?? Texto(m, "shortName"),
            Preco: atual,
            Moeda: Texto(m, "currency") ?? "USD",
            PrecoEmReais: null,
            VariacaoDiaPercentual: variacao,
            Horario: horario,
            Fonte: "yahoo");
    }

    /// <summary>Como o Yahoo chama o ativo: WEGE3 → WEGE3.SA, USD → USDBRL=X, AAPL → AAPL.</summary>
    public static string SimboloYahoo(string ticker) =>
        Tickers.EhB3(ticker) ? $"{ticker}.SA" :
        Tickers.EhMoeda(ticker) ? $"{ticker}BRL=X" :
        ticker;

    private static string? Texto(JsonElement e, string nome) =>
        e.TryGetProperty(nome, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
