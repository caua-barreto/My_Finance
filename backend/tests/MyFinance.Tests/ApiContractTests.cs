// =====================================================================
// CONTRATO COM O FRONTEND
//
// O código é em inglês, mas os nomes do JSON são em português e o frontend
// (e os dados salvos no navegador) dependem deles. Cada teste lê um JSON
// e grava de novo: se um campo mudar de nome, ele some e o teste falha.
// =====================================================================

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Indicators.Dtos;
using MyFinance.Application.Investments.Dtos;
using MyFinance.Application.Portfolio.Dtos;
using MyFinance.Application.Proposals.Dtos;
using MyFinance.Application.Quotes;
using MyFinance.Application.StatementImport.Dtos;
using MyFinance.Application.Transactions.Dtos;

namespace MyFinance.Tests;

public partial class ApiContractTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private const string Proposal = """
        {"acao":"alterar","entidade":"transacao","id":7,
         "transacao":{"descricao":"iFood","valor":54,"data":"2026-12-03T00:00:00","tipo":2,"categoria":"Lazer"},
         "investimento":{"ticker":"PETR4","quantidade":10,"precoMedio":30.5,"data":"2026-12-03T00:00:00"},
         "motivo":"m","duplicada":true,"origem":"chat"}
        """;

    private const string Summary = """
        {"total":100,"quantidade":2,"porCategoria":[{"categoria":"Lazer","valor":100,"percentual":100}],
         "anterior":{"total":80,"porCategoria":[{"categoria":"Mercado","valor":80,"percentual":100}]}}
        """;

    private const string Context = $$$"""
        {"periodo":"dez/26","mesEmAndamento":{"dia":19,"diasNoMes":31},"receitas":{{{Summary}}},"despesas":{{{Summary}}},
         "sobraMediaMensal":500,"despesaMediaMensal":3000,
         "metas":[{"nome":"Viagem","alvo":6000,"guardado":1200,"prazo":"2027-12","mesesRestantes":12}],
         "perfil":"Moro sozinho.",
         "carteira":{"patrimonio":1000,"investido":900,"rentabilidade":11.1,
           "classes":[{"classe":"Ações","valor":1000,"percentual":100}],
           "ativos":[{"nome":"PETR4","classe":"Ações","atual":1000,"rendimento":11.1}]},
         "indicadores":{"dolar":5.4,"selic":14.25,"ipca":4.7,"igpm":3.9}}
        """;

    private static void AssertRoundTrip<T>(string json)
    {
        var compact = BetweenTokens().Replace(json, "");
        Assert.Equal(compact, JsonSerializer.Serialize(JsonSerializer.Deserialize<T>(compact, Web), Web));
    }

    [Fact]
    public void Analysis_request_and_response_keep_their_names()
    {
        AssertRoundTrip<PedidoAnalise>($$$"""{"secao":"resumo","contexto":{{{Context}}}}""");
        AssertRoundTrip<Analise>("""
            {"topicos":["Um."],"geradaEm":"2026-12-19T12:00:00Z",
             "insights":[{"tom":"dica","titulo":"T","texto":"X"}],
             "sugestoesDeMetas":[{"nome":"Carro","alvo":5000,"prazo":"2027-12","motivo":"m"}],
             "paraOResumo":["Destaque"]}
            """);
    }

    [Fact]
    public void Chat_request_and_response_keep_their_names()
    {
        AssertRoundTrip<PedidoConversa>($$$"""
            {"secao":"despesas","contexto":{{{Context}}},
             "historico":[{"autor":"voce","texto":"Oi","em":"2026-12-19T12:00:00"}],"pergunta":"Quanto?"}
            """);
        AssertRoundTrip<RespostaConversa>($$$"""{"texto":"Ok","propostas":[{{{Proposal}}}]}""");
    }

    [Fact]
    public void Proposals_keep_their_names()
    {
        AssertRoundTrip<PedidoAplicar>($$$"""{"propostas":[{{{Proposal}}}]}""");
        AssertRoundTrip<ErroDeProposta>("""{"indice":1,"mensagem":"m"}""");
        AssertRoundTrip<ResultadoAplicar>("""
            {"transacoes":[{"id":1,"description":"d","amount":10,"date":"2026-12-03T00:00:00","type":2,"category":"c","origem":"chat","impressao":"a1"}],
             "transacoesExcluidas":[2],
             "investimentos":[{"id":3,"quantity":1,"averagePrice":2,"date":"2026-12-03T00:00:00","type":1,"ticker":"PETR4"}],
             "investimentosExcluidos":[4]}
            """);
        AssertRoundTrip<ResultadoDaImportacao>($$$"""{"propostas":[{{{Proposal}}}],"avisos":["a"],"origem":"csv"}""");
    }

    [Fact]
    public void Quotes_portfolio_and_indicators_keep_their_names()
    {
        AssertRoundTrip<Cotacao>("""
            {"ticker":"AAPL","nome":"Apple","preco":300,"moeda":"USD","precoEmReais":1650,"variacaoDiaPercentual":2.75,
             "horario":"2026-12-18T21:00:00+00:00","fonte":"yahoo","desatualizada":true}
            """);
        AssertRoundTrip<ItemDaCarteira>("""
            {"id":1,"nome":"PETR4","ticker":"PETR4","classe":"Ações","quantidade":10,"precoMedio":30,"investido":300,
             "precoAtual":40,"atual":400,"rendimento":33.33,"fonte":"brapi","horario":"2026-12-18T21:00:00+00:00","desatualizada":false}
            """);
        AssertRoundTrip<IndicatorsResponse>("""{"dolar":5.4,"selic":14.25,"ipca":4.7,"igpm":3.9}""");
    }

    [Fact]
    public void Fixed_income_adds_rates_to_the_common_fields()
    {
        var json = JsonSerializer.Serialize(new FixedIncomeResponse { Id = 1, Ticker = "CDB", PosfixRate = 110 }, Web);
        Assert.Contains("\"posfixRate\":110", json);
        Assert.Contains("\"prefixRate\":null", json);
        Assert.Contains("\"lastDate\":", json);
        Assert.Contains("\"averagePrice\":", json);
    }

    /// <summary>Quebras de linha e recuos do literal, para comparar com o JSON sem espaços.</summary>
    [GeneratedRegex(@"\r?\n\s*")]
    private static partial Regex BetweenTokens();
}
