// =====================================================================
// CLASSIFICADOR DE ATIVOS
//
// Descobre a classe de um ticker pela busca da brapi, que não pede token:
//   GET {BaseUrlBrapi}/api/v2/tickers?search=HASH11&limit=5
//   stock → Ações · fund/fii → Fundos imobiliários · fund/etf → ETFs · bdr → Internacional
// Fora da B3 (AAPL, USD) é sempre Internacional. Resultado guardado por 7 dias.
// =====================================================================

using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace MyFinance.API.Cotacoes;

public static class Classes
{
    public const string Acoes = "Ações";
    public const string Fiis = "Fundos imobiliários";
    public const string Etfs = "ETFs";
    public const string Internacional = "Internacional";
    public const string RendaFixa = "Renda fixa";
}

public class ClassificadorDeAtivos(
    IHttpClientFactory fabrica,
    IMemoryCache cache,
    IOptionsMonitor<CotacoesOpcoes> opcoes,
    ILogger<ClassificadorDeAtivos> log)
{
    public async Task<string> ClasseAsync(string ticker, CancellationToken ct)
    {
        var t = Tickers.Normalizar(ticker);
        if (!Tickers.EhB3(t)) return Classes.Internacional;
        if (cache.TryGetValue($"classe:{t}", out string? guardada) && guardada is not null) return guardada;

        var o = opcoes.CurrentValue;
        try
        {
            using var tempo = CancellationTokenSource.CreateLinkedTokenSource(ct);
            tempo.CancelAfter(TimeSpan.FromSeconds(o.TimeoutSegundos));
            var url = $"{o.BaseUrlBrapi.TrimEnd('/')}/api/v2/tickers?search={Uri.EscapeDataString(t)}&limit=5";
            using var resposta = await fabrica.CreateClient(BrapiFonte.Cliente).GetAsync(url, tempo.Token);
            if (resposta.IsSuccessStatusCode && Ler(await resposta.Content.ReadAsStringAsync(tempo.Token), t) is { } classe)
            {
                cache.Set($"classe:{t}", classe, TimeSpan.FromDays(7));
                return classe;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            log.LogWarning("Não deu para classificar {Ticker} ({Motivo}). Usando Ações por enquanto.", t, ex.Message);
        }
        return Classes.Acoes; // não vai para o cache: a próxima busca tenta de novo
    }

    public static string? Ler(string json, string ticker)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("results", out var resultados)) return null;
        foreach (var r in resultados.EnumerateArray())
        {
            if (!string.Equals(r.TryGetProperty("symbol", out var s) ? s.GetString() : null, ticker, StringComparison.OrdinalIgnoreCase))
                continue;
            var tipo = r.TryGetProperty("assetType", out var a) ? a.GetString()?.ToLowerInvariant() : null;
            var subtipo = r.TryGetProperty("subType", out var b) ? b.GetString()?.ToLowerInvariant() : null;
            return Mapear(tipo, subtipo);
        }
        return null;
    }

    public static string Mapear(string? tipo, string? subtipo) => (tipo, subtipo) switch
    {
        ("bdr", _) => Classes.Internacional,
        ("fund", "etf") => Classes.Etfs,
        ("fund", _) => Classes.Fiis, // fii, fiagro e outros fundos listados
        _ => Classes.Acoes,          // stock (ações e units) e o que vier de novo
    };
}
