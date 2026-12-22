using System.Collections.Concurrent;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using MyFinance.Application.Portfolio;
using MyFinance.Application.Portfolio.Dtos;
using MyFinance.Application.Quotes;
using MyFinance.Domain.Investments;
using MyFinance.Infrastructure.Data;
using MyFinance.Infrastructure.Quotes;

namespace MyFinance.Tests;

// ---------------------------------------------------------------------
// Respostas reais (encurtadas) gravadas da brapi e do Yahoo em 20/12/2026.
// ---------------------------------------------------------------------
internal static class Respostas
{
    public const string BrapiPetr4 = """
        {"results":[{"requestedSymbol":"PETR4","symbol":"PETR4","changed":false,"data":{
          "shortName":"PETR4","longName":"Petroleo Brasileiro SA Pfd","currency":"BRL",
          "regularMarketPrice":40.69,"regularMarketChange":0.6,"regularMarketChangePercent":1.5,
          "regularMarketTime":"2026-12-18T21:00:00.000Z","regularMarketPreviousClose":40.09}}],
         "requestedAt":"2026-12-20T15:42:08.127Z","took":0}
        """;

    public const string BrapiVazio = """{"results":[],"requestedAt":"2026-12-20T15:42:08.127Z"}""";

    public static string Yahoo(string simbolo, decimal preco, decimal anterior, string moeda = "BRL", string nome = "Ativo") => $$$"""
        {"chart":{"result":[{"meta":{"currency":"{{{moeda}}}","symbol":"{{{simbolo}}}","longName":"{{{nome}}}",
          "regularMarketPrice":{{{preco.ToString(System.Globalization.CultureInfo.InvariantCulture)}}},
          "chartPreviousClose":{{{anterior.ToString(System.Globalization.CultureInfo.InvariantCulture)}}},
          "regularMarketTime":1797627600,"instrumentType":"EQUITY"}}],"error":null}}
        """;

    public static string Tickers(string simbolo, string tipo, string subtipo) => $$$"""
        {"results":[{"symbol":"{{{simbolo}}}","name":"x","assetType":"{{{tipo}}}","subType":"{{{subtipo}}}","exchange":"B3"},
                    {"symbol":"{{{simbolo}}}F","name":"x","assetType":"stock","subType":"stock","exchange":"B3"}]}
        """;
}

/// <summary>IHttpClientFactory falso: responde com uma função e conta os pedidos por host.</summary>
internal class FabricaFalsa(Func<HttpRequestMessage, HttpResponseMessage> responder) : IHttpClientFactory
{
    public ConcurrentBag<HttpRequestMessage> Pedidos { get; } = [];
    public int Chamadas(string trecho) => Pedidos.Count(p => p.RequestUri!.ToString().Contains(trecho));

    public HttpClient CreateClient(string name) => new(new Manipulador(this, responder));

    private class Manipulador(FabricaFalsa dono, Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            dono.Pedidos.Add(request);
            await Task.Delay(20, ct); // dá tempo de pedidos simultâneos se encontrarem
            return responder(request);
        }
    }
}

internal static class Cot
{
    public static HttpResponseMessage Json(string corpo, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(corpo, System.Text.Encoding.UTF8, "application/json") };

    public static CotacoesOpcoes Opcoes(string? token = "token-de-teste") => new() { BrapiToken = token };

    public static (ServicoDeCotacoes Servico, BrapiFonte Brapi) Criar(FabricaFalsa fabrica, CotacoesOpcoes? opcoes = null, IMemoryCache? cache = null)
    {
        var monitor = new MonitorFixo<CotacoesOpcoes>(opcoes ?? Opcoes());
        var brapi = new BrapiFonte(fabrica, monitor, new RelogioFixo(), NullLogger<BrapiFonte>.Instance);
        var yahoo = new YahooFonte(fabrica, monitor);
        var servico = new ServicoDeCotacoes([brapi, yahoo], cache ?? new MemoryCache(new MemoryCacheOptions()),
            monitor, NullLogger<ServicoDeCotacoes>.Instance);
        return (servico, brapi);
    }
}

public class TickersTests
{
    [Theory]
    [InlineData("PETR4", true)]
    [InlineData("TAEE11", true)]
    [InlineData("PETR4F", true)]
    [InlineData("AAPL34", true)]
    [InlineData("AAPL", false)]
    [InlineData("USD", false)]
    [InlineData("TESOURO SELIC 2031", false)]
    public void Reconhece_tickers_da_B3(string ticker, bool esperado) =>
        Assert.Equal(esperado, Tickers.EhB3(ticker));

    [Theory]
    [InlineData("WEGE3", "WEGE3.SA")]
    [InlineData("USD", "USDBRL=X")]
    [InlineData("AAPL", "AAPL")]
    public void Monta_o_simbolo_do_Yahoo(string ticker, string esperado) =>
        Assert.Equal(esperado, YahooFonte.SimboloYahoo(ticker));
}

public class LeituraDasFontesTests
{
    [Fact]
    public void Le_a_resposta_v2_da_brapi()
    {
        var c = BrapiFonte.Ler(Respostas.BrapiPetr4, "PETR4")!;
        Assert.Equal(40.69m, c.Preco);
        Assert.Equal("BRL", c.Moeda);
        Assert.Equal(1.5m, c.VariacaoDiaPercentual);
        Assert.Equal("Petroleo Brasileiro SA Pfd", c.Nome);
        Assert.Equal(new DateTimeOffset(2026, 12, 18, 21, 0, 0, TimeSpan.Zero), c.Horario);
        Assert.Equal("brapi", c.Fonte);
    }

    [Fact]
    public void Brapi_sem_resultados_e_nulo() => Assert.Null(BrapiFonte.Ler(Respostas.BrapiVazio, "XPTO3"));

    [Fact]
    public void Le_a_resposta_do_Yahoo_e_calcula_a_variacao()
    {
        var c = YahooFonte.Ler(Respostas.Yahoo("AAPL", 337.76m, 328.73m, "USD", "Apple Inc."), "AAPL")!;
        Assert.Equal(337.76m, c.Preco);
        Assert.Equal("USD", c.Moeda);
        Assert.Equal(2.75m, c.VariacaoDiaPercentual);
        Assert.Equal("yahoo", c.Fonte);
    }

    [Theory]
    [InlineData("stock", "stock", "Ações")]
    [InlineData("stock", "unit", "Ações")]
    [InlineData("fund", "fii", "Fundos imobiliários")]
    [InlineData("fund", "etf", "ETFs")]
    [InlineData("bdr", "bdr", "Internacional")]
    public void Classifica_pelo_tipo_da_brapi(string tipo, string subtipo, string esperado) =>
        Assert.Equal(esperado, ClassificadorDeAtivos.Mapear(tipo, subtipo));

    [Fact]
    public void Classificador_usa_so_o_simbolo_exato() =>
        Assert.Equal("ETFs", ClassificadorDeAtivos.Ler(Respostas.Tickers("HASH11", "fund", "etf"), "HASH11"));
}

public class ServicoDeCotacoesTests
{
    [Fact]
    public async Task B3_vai_para_a_brapi_com_token_no_cabecalho()
    {
        var fabrica = new FabricaFalsa(_ => Cot.Json(Respostas.BrapiPetr4));
        var (servico, _) = Cot.Criar(fabrica);

        var c = await servico.BuscarAsync("petr4", CancellationToken.None);

        Assert.Equal("brapi", c!.Fonte);
        Assert.Equal(40.69m, c.PrecoEmReais);
        var pedido = Assert.Single(fabrica.Pedidos);
        Assert.Equal("Bearer", pedido.Headers.Authorization!.Scheme);
        Assert.DoesNotContain("token", pedido.RequestUri!.Query); // nunca na URL
    }

    [Fact]
    public async Task Sem_token_usa_o_Yahoo()
    {
        var fabrica = new FabricaFalsa(r => Cot.Json(Respostas.Yahoo("WEGE3.SA", 47.31m, 47m)));
        var (servico, _) = Cot.Criar(fabrica, Cot.Opcoes(token: null));

        var c = await servico.BuscarAsync("WEGE3", CancellationToken.None);

        Assert.Equal("yahoo", c!.Fonte);
        Assert.Equal(0, fabrica.Chamadas("brapi"));
        Assert.Contains("WEGE3.SA", fabrica.Pedidos.Single().RequestUri!.ToString());
    }

    [Fact]
    public async Task Erro_429_pausa_a_brapi_e_usa_o_Yahoo()
    {
        var fabrica = new FabricaFalsa(r => r.RequestUri!.Host.Contains("brapi")
            ? Cot.Json("""{"error":true}""", HttpStatusCode.TooManyRequests)
            : Cot.Json(Respostas.Yahoo("X.SA", 10m, 10m)));
        var (servico, brapi) = Cot.Criar(fabrica);

        var primeira = await servico.BuscarAsync("PETR4", CancellationToken.None);
        var segunda = await servico.BuscarAsync("VALE3", CancellationToken.None);

        Assert.Equal("yahoo", primeira!.Fonte);
        Assert.Equal("yahoo", segunda!.Fonte);
        Assert.Equal(1, fabrica.Chamadas("brapi")); // pausada: o segundo nem tenta
        Assert.True(brapi.PausadaAte > new RelogioFixo().GetUtcNow());
    }

    [Fact]
    public async Task Cota_quase_no_fim_pausa_a_brapi_depois_da_resposta()
    {
        var fabrica = new FabricaFalsa(r =>
        {
            if (!r.RequestUri!.Host.Contains("brapi")) return Cot.Json(Respostas.Yahoo("X.SA", 10m, 10m));
            var resposta = Cot.Json(Respostas.BrapiPetr4);
            resposta.Headers.Add("RateLimit-Limit", "1000");
            resposta.Headers.Add("RateLimit-Remaining", "12"); // abaixo da reserva (30)
            resposta.Headers.Add("RateLimit-Reset", "86400");
            return resposta;
        });
        var (servico, _) = Cot.Criar(fabrica);

        var primeira = await servico.BuscarAsync("PETR4", CancellationToken.None);
        var segunda = await servico.BuscarAsync("VALE3", CancellationToken.None);

        Assert.Equal("brapi", primeira!.Fonte); // esta ainda veio
        Assert.Equal("yahoo", segunda!.Fonte);  // a próxima já vai para o Yahoo
    }

    [Fact]
    public async Task Janela_curta_de_limite_nao_pausa_a_brapi()
    {
        var fabrica = new FabricaFalsa(_ =>
        {
            var resposta = Cot.Json(Respostas.BrapiPetr4);
            resposta.Headers.Add("RateLimit-Limit", "20");
            resposta.Headers.Add("RateLimit-Remaining", "19");
            return resposta;
        });
        var (servico, _) = Cot.Criar(fabrica);

        await servico.BuscarAsync("PETR4", CancellationToken.None);
        var segunda = await servico.BuscarAsync("VALE3", CancellationToken.None);

        Assert.Equal("brapi", segunda!.Fonte);
    }

    [Fact]
    public async Task Cache_evita_nova_chamada_e_pedidos_simultaneos_viram_um()
    {
        var fabrica = new FabricaFalsa(_ => Cot.Json(Respostas.BrapiPetr4));
        var (servico, _) = Cot.Criar(fabrica);

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => servico.BuscarAsync("PETR4", CancellationToken.None)));
        await servico.BuscarAsync("PETR4", CancellationToken.None);

        Assert.Single(fabrica.Pedidos);
    }

    [Fact]
    public async Task Tudo_falhando_devolve_o_ultimo_preco_marcado_como_desatualizado()
    {
        var falhar = false;
        var fabrica = new FabricaFalsa(_ => falhar
            ? new HttpResponseMessage(HttpStatusCode.InternalServerError)
            : Cot.Json(Respostas.BrapiPetr4));
        var opcoes = Cot.Opcoes();
        opcoes.CacheMinutos = 0; // sem cache curto: força buscar de novo
        var (servico, _) = Cot.Criar(fabrica, opcoes);

        var boa = await servico.BuscarAsync("PETR4", CancellationToken.None);
        falhar = true;
        var velha = await servico.BuscarAsync("PETR4", CancellationToken.None);

        Assert.False(boa!.Desatualizada);
        Assert.True(velha!.Desatualizada);
        Assert.Equal(40.69m, velha.Preco);
    }

    [Fact]
    public async Task Preco_em_dolar_e_convertido_para_reais()
    {
        var fabrica = new FabricaFalsa(r => r.RequestUri!.ToString().Contains("USDBRL")
            ? Cot.Json(Respostas.Yahoo("USDBRL=X", 5.5m, 5.5m, "BRL"))
            : Cot.Json(Respostas.Yahoo("AAPL", 300m, 300m, "USD")));
        var (servico, _) = Cot.Criar(fabrica);

        var apple = await servico.BuscarAsync("AAPL", CancellationToken.None);
        var dolar = await servico.BuscarAsync("USD", CancellationToken.None);

        Assert.Equal(1650m, apple!.PrecoEmReais);
        Assert.Equal(5.5m, dolar!.PrecoEmReais);
        Assert.Equal(1, fabrica.Chamadas("USDBRL")); // o câmbio também vem do cache
    }

    [Fact]
    public async Task Ticker_desconhecido_fica_fora_da_lista()
    {
        var fabrica = new FabricaFalsa(r => r.RequestUri!.Host.Contains("brapi")
            ? Cot.Json(Respostas.BrapiVazio)
            : new HttpResponseMessage(HttpStatusCode.NotFound));
        var (servico, _) = Cot.Criar(fabrica);

        var lista = await servico.BuscarVariasAsync(["XPTO3"], CancellationToken.None);

        Assert.Empty(lista);
    }
}

public class ServicoDeCarteiraTests
{
    [Fact]
    public async Task Calcula_renda_variavel_pelo_preco_e_renda_fixa_pelo_valor_aplicado()
    {
        var banco = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:").Options;
        await using var db = new AppDbContext(banco);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        db.Equities.Add(new Equity { Ticker = "PETR4", Quantity = 100, AveragePrice = 30m, Type = InvestmentType.Equity });
        db.FixedIncomes.Add(new FixedIncome { Ticker = "LCI BTG 2027", Quantity = 5, AveragePrice = 1000m, Type = InvestmentType.FixedIncome });
        await db.SaveChangesAsync();

        var fabrica = new FabricaFalsa(r => r.RequestUri!.ToString().Contains("/tickers")
            ? Cot.Json(Respostas.Tickers("PETR4", "stock", "stock"))
            : Cot.Json(Respostas.BrapiPetr4));
        var monitor = new MonitorFixo<CotacoesOpcoes>(Cot.Opcoes());
        var cache = new MemoryCache(new MemoryCacheOptions());
        var (servico, _) = Cot.Criar(fabrica, monitor.CurrentValue, cache);
        var classificador = new ClassificadorDeAtivos(fabrica, cache, monitor, NullLogger<ClassificadorDeAtivos>.Instance);

        var itens = await new ServicoDeCarteira(db, servico, classificador).MontarAsync(CancellationToken.None);

        var lci = itens.Single(i => i.Classe == "Renda fixa");
        Assert.Equal(5000m, lci.Atual);
        Assert.Equal("valor aplicado", lci.Fonte);

        var petr = itens.Single(i => i.Ticker == "PETR4");
        Assert.Equal("Ações", petr.Classe);
        Assert.Equal(3000m, petr.Investido);
        Assert.Equal(4069m, petr.Atual);
        Assert.Equal(35.63m, petr.Rendimento);
        Assert.Equal("brapi", petr.Fonte);
        Assert.Equal(lci, itens[0]); // maior valor primeiro
    }
}

public class ConfiguracaoDasCotacoesTests
{
    [Fact]
    public void Secao_Cotacoes_do_configs_json_real_e_valida()
    {
        var opcoes = Configuracoes.Ler<CotacoesOpcoes>(CotacoesOpcoes.Secao);
        Assert.True(new ValidarCotacoes().Validate(null, opcoes).Succeeded);
        Assert.Null(opcoes.BrapiToken); // o token nunca fica no arquivo
        Assert.Equal(30, opcoes.CacheMinutos);
    }

    [Fact]
    public void Valores_invalidos_sao_recusados()
    {
        var resultado = new ValidarCotacoes().Validate(null, new CotacoesOpcoes { BaseUrlBrapi = "nao-e-url", TimeoutSegundos = 0 });
        Assert.True(resultado.Failed);
        Assert.Contains("BaseUrlBrapi", resultado.FailureMessage);
    }
}
