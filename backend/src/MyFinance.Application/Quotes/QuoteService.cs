// =====================================================================
// SERVIÇO DE COTAÇÕES
//
//   pedido ─► cache (30 min) ─► fontes em ordem (brapi, depois Yahoo) ─► reais
//                                     │ todas falharam
//                                     ▼
//                         último preço guardado (Desatualizada = true)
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

public class ServicoDeCotacoes(
    IEnumerable<IFonteDeCotacao> fontes,
    IMemoryCache cache,
    IOptionsMonitor<CotacoesOpcoes> opcoes,
    ILogger<ServicoDeCotacoes> log)
{
    private readonly ChamadasEmAndamento<Cotacao?> _emAndamento = new();
    private readonly IFonteDeCotacao[] _fontes = fontes.ToArray();

    public async Task<Cotacao?> BuscarAsync(string ticker, CancellationToken ct)
    {
        var t = Tickers.Normalizar(ticker);
        if (t.Length == 0) return null;
        if (cache.TryGetValue(ChaveAtual(t), out Cotacao? guardada)) return guardada;

        // Sem o token de quem pediu: se ele desistir, a busca termina e fica no cache para o próximo.
        return await _emAndamento
            .ObterOuIniciar(ChaveAtual(t), () => BuscarNasFontesAsync(t))
            .WaitAsync(ct);
    }

    /// <summary>Várias de uma vez, em paralelo (a brapi já se limita a uma chamada por vez).</summary>
    public async Task<List<Cotacao>> BuscarVariasAsync(IEnumerable<string> tickers, CancellationToken ct)
    {
        var distintos = tickers.Select(Tickers.Normalizar).Where(t => t.Length > 0).Distinct().ToList();
        var resultados = await Task.WhenAll(distintos.Select(t => BuscarAsync(t, ct)));
        return resultados.OfType<Cotacao>().ToList();
    }

    private async Task<Cotacao?> BuscarNasFontesAsync(string t)
    {
        var o = opcoes.CurrentValue;
        foreach (var fonte in _fontes)
        {
            if (!fonte.Atende(t)) continue;
            try
            {
                var cotacao = await fonte.BuscarAsync(t, CancellationToken.None);
                if (cotacao is null) continue;

                cotacao = await EmReaisAsync(cotacao);
                if (o.CacheMinutos > 0)
                    cache.Set(ChaveAtual(t), cotacao, TimeSpan.FromMinutes(o.CacheMinutos));
                if (o.DiasParaGuardarUltimoPreco > 0)
                    cache.Set(ChaveUltima(t), cotacao, TimeSpan.FromDays(o.DiasParaGuardarUltimoPreco));
                log.LogInformation("Cotação de {Ticker} via {Fonte}.", t, fonte.Nome);
                return cotacao;
            }
            catch (FonteIndisponivelException ex)
            {
                log.LogWarning("Cotação de {Ticker}: {Fonte} falhou ({Motivo}). Tentando a próxima fonte.", t, fonte.Nome, ex.Message);
            }
        }

        if (cache.TryGetValue(ChaveUltima(t), out Cotacao? ultima) && ultima is not null)
        {
            log.LogWarning("Cotação de {Ticker}: todas as fontes falharam. Usando o último preço guardado.", t);
            return ultima with { Desatualizada = true };
        }
        log.LogWarning("Cotação de {Ticker}: nenhuma fonte encontrou o ativo.", t);
        return null;
    }

    private async Task<Cotacao> EmReaisAsync(Cotacao c)
    {
        if (c.Moeda.Equals("BRL", StringComparison.OrdinalIgnoreCase))
            return c with { PrecoEmReais = c.Preco };

        // A moeda vira um ticker (USD → USDBRL=X no Yahoo) e passa pelo mesmo cache.
        var cambio = await BuscarAsync(c.Moeda, CancellationToken.None);
        return cambio?.PrecoEmReais is { } taxa && cambio.Moeda.Equals("BRL", StringComparison.OrdinalIgnoreCase)
            ? c with { PrecoEmReais = Math.Round(c.Preco * taxa, 4) }
            : c; // sem câmbio: PrecoEmReais fica nulo e a carteira avisa
    }

    private static string ChaveAtual(string t) => $"cotacao:{t}";
    private static string ChaveUltima(string t) => $"ultima:{t}";
}
