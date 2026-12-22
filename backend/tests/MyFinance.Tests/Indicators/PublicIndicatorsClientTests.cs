// =====================================================================
// PUBLIC INDICATORS CLIENT TESTS (IPCA e IGP-M em 12 meses, cache e fontes independentes)
// =====================================================================

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Facts;
using MyFinance.Application.Indicators.Dtos;
using MyFinance.Infrastructure.Indicators;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.Indicators;

public class PublicIndicatorsClientTests
{
    private static readonly string IgpmTwelveMonths =
        "[" + string.Join(",", Enumerable.Range(1, 12).Select(m => $$"""{"data":"01/{{m:00}}/2026","valor":"1.00"}""")) + "]";

    private static FakeHttpHandler Sources() => new(new()
    {
        ["awesomeapi"] = """{"USDBRL":{"bid":"5.4321"}}""",
        ["sgs.432/"] = """[{"data":"11/12/2026","valor":"14.25"}]""",
        ["sgs.13522/"] = """[{"data":"01/11/2026","valor":"4.82"}]""",
        ["sgs.189/"] = IgpmTwelveMonths,
    });

    private static PublicIndicatorsClient Create(FakeHttpHandler http, IMemoryCache? cache = null) =>
        new(new HttpClient(http), cache ?? new MemoryCache(new MemoryCacheOptions()), NullLogger<PublicIndicatorsClient>.Instance);

    [Fact]
    public void Twelve_months_of_1_percent_compound_to_12_68() =>
        Assert.Equal(12.68m, PublicIndicatorsClient.Compound(Enumerable.Repeat(1m, 12)));

    [Fact]
    public async Task Reads_12_month_ipca_and_compounds_igpm()
    {
        var http = Sources();
        var r = await Create(http).GetAsync();

        Assert.Equal((5.4321m, 14.25m, 4.82m, 12.68m), (r.Dollar, r.Selic, r.Ipca, r.Igpm));
        Assert.Contains(http.Requests, u => u.Contains("sgs.13522/dados/ultimos/1?"));
        Assert.Contains(http.Requests, u => u.Contains("sgs.189/dados/ultimos/12?"));
        Assert.DoesNotContain(http.Requests, u => u.Contains("ipeadata"));
    }

    [Fact]
    public async Task One_offline_source_does_not_break_the_others()
    {
        var http = Sources();
        http.Offline.Add("sgs.13522/");

        var r = await Create(http).GetAsync();

        Assert.Null(r.Ipca);
        Assert.Equal((5.4321m, 14.25m, 12.68m), (r.Dollar!.Value, r.Selic!.Value, r.Igpm!.Value));
    }

    [Fact]
    public async Task Second_call_comes_from_the_cache_without_http()
    {
        var http = Sources();
        var indicators = Create(http);

        await indicators.GetAsync();
        var before = http.Requests.Count;
        await indicators.GetAsync();

        Assert.Equal(4, before);
        Assert.Equal(before, http.Requests.Count);
    }

    [Fact]
    public async Task Source_that_goes_down_later_returns_the_last_valid_value()
    {
        var http = Sources();
        var cache = new MemoryCache(new MemoryCacheOptions());
        await Create(http, cache).GetAsync();

        cache.Remove("indicador:ipca12m");   // o prazo de 6 h venceu
        http.Offline.Add("sgs.13522/");     // e a fonte caiu
        var r = await Create(http, cache).GetAsync();

        Assert.Equal(4.82m, r.Ipca);
    }

    [Fact]
    public async Task Igpm_with_fewer_than_12_months_is_treated_as_failure()
    {
        var http = new FakeHttpHandler(new() { ["sgs.189/"] = """[{"data":"01/11/2026","valor":"0.5"}]""" });
        var r = await Create(http).GetAsync();
        Assert.Equal((null, null, null, null), (r.Dollar, r.Selic, r.Ipca, r.Igpm));
    }

    [Fact]
    public void Fact_sheet_labels_12_months_and_omits_what_is_missing()
    {
        var facts = FactSheetBuilder.Build(new FinancialContext("dez/26", Indicators: new(5.4m, null, 4.82m, null)));

        Assert.Contains("IPCA acumulado em 12 meses", facts);
        Assert.DoesNotContain("Selic", facts);
        Assert.DoesNotContain("IGP-M", facts);
    }
}
