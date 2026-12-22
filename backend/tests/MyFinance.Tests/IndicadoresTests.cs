// D2: IPCA e IGP-M em 12 meses (não o mês), cache e fontes independentes.

using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Facts;
using MyFinance.Application.Indicators.Dtos;
using MyFinance.Infrastructure.Indicators;

namespace MyFinance.Tests;

/// <summary>Responde por trecho da URL e conta as chamadas. Rota fora do mapa = 500.</summary>
public class HttpFalso(Dictionary<string, string> respostas) : HttpMessageHandler
{
    public List<string> Pedidos { get; } = [];
    public HashSet<string> ForaDoAr { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken ct)
    {
        var url = pedido.RequestUri!.ToString();
        Pedidos.Add(url);
        var chave = respostas.Keys.FirstOrDefault(url.Contains);
        if (chave is null || ForaDoAr.Contains(chave))
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(respostas[chave], Encoding.UTF8, "application/json"),
        });
    }
}

public class IndicadoresTests
{
    private static readonly string IgpmDozeMeses =
        "[" + string.Join(",", Enumerable.Range(1, 12).Select(m => $$"""{"data":"01/{{m:00}}/2026","valor":"1.00"}""")) + "]";

    private static HttpFalso Fontes() => new(new()
    {
        ["awesomeapi"] = """{"USDBRL":{"bid":"5.4321"}}""",
        ["sgs.432/"] = """[{"data":"11/12/2026","valor":"14.25"}]""",
        ["sgs.13522/"] = """[{"data":"01/11/2026","valor":"4.82"}]""",
        ["sgs.189/"] = IgpmDozeMeses,
    });

    private static PublicIndicatorsClient Criar(HttpFalso http, IMemoryCache? cache = null) =>
        new(new HttpClient(http), cache ?? new MemoryCache(new MemoryCacheOptions()), NullLogger<PublicIndicatorsClient>.Instance);

    [Fact]
    public void Doze_meses_de_1_por_cento_compoem_12_68() =>
        Assert.Equal(12.68m, PublicIndicatorsClient.Compor(Enumerable.Repeat(1m, 12)));

    [Fact]
    public async Task Le_o_ipca_de_12_meses_e_compoe_o_igpm()
    {
        var http = Fontes();
        var r = await Criar(http).BuscarAsync();

        Assert.Equal((5.4321m, 14.25m, 4.82m, 12.68m), (r.Dolar, r.Selic, r.Ipca, r.Igpm));
        Assert.Contains(http.Pedidos, u => u.Contains("sgs.13522/dados/ultimos/1?"));
        Assert.Contains(http.Pedidos, u => u.Contains("sgs.189/dados/ultimos/12?"));
        Assert.DoesNotContain(http.Pedidos, u => u.Contains("ipeadata"));
    }

    [Fact]
    public async Task Uma_fonte_fora_do_ar_nao_derruba_as_outras()
    {
        var http = Fontes();
        http.ForaDoAr.Add("sgs.13522/");

        var r = await Criar(http).BuscarAsync();

        Assert.Null(r.Ipca);
        Assert.Equal((5.4321m, 14.25m, 12.68m), (r.Dolar!.Value, r.Selic!.Value, r.Igpm!.Value));
    }

    [Fact]
    public async Task Segunda_chamada_vem_do_cache_sem_http()
    {
        var http = Fontes();
        var indicadores = Criar(http);

        await indicadores.BuscarAsync();
        var antes = http.Pedidos.Count;
        await indicadores.BuscarAsync();

        Assert.Equal(4, antes);
        Assert.Equal(antes, http.Pedidos.Count);
    }

    [Fact]
    public async Task Fonte_que_cai_depois_devolve_o_ultimo_valor_valido()
    {
        var http = Fontes();
        var cache = new MemoryCache(new MemoryCacheOptions());
        await Criar(http, cache).BuscarAsync();

        cache.Remove("indicador:ipca12m");   // o prazo de 6 h venceu
        http.ForaDoAr.Add("sgs.13522/");     // e a fonte caiu
        var r = await Criar(http, cache).BuscarAsync();

        Assert.Equal(4.82m, r.Ipca);
    }

    [Fact]
    public async Task Igpm_com_menos_de_12_meses_e_tratado_como_falha()
    {
        var http = new HttpFalso(new() { ["sgs.189/"] = """[{"data":"01/11/2026","valor":"0.5"}]""" });
        var r = await Criar(http).BuscarAsync();
        Assert.Equal((null, null, null, null), (r.Dolar, r.Selic, r.Ipca, r.Igpm));
    }

    [Fact]
    public void Folha_de_fatos_rotula_12_meses_e_omite_o_que_faltou()
    {
        var fatos = CalculadoraDeFatos.Montar(new ContextoFinanceiro("dez/26", Indicadores: new(5.4m, null, 4.82m, null)));

        Assert.Contains("IPCA acumulado em 12 meses", fatos);
        Assert.DoesNotContain("Selic", fatos);
        Assert.DoesNotContain("IGP-M", fatos);
    }
}
