// =====================================================================
// SAMPLE RESPONSES (respostas reais (encurtadas) da brapi e do Yahoo, de 20/12/2026)
// =====================================================================

namespace MyFinance.Tests.Support;

// Respostas reais (encurtadas) gravadas da brapi e do Yahoo em 20/12/2026.
internal static class SampleResponses
{
    public const string BrapiPetr4 = """
        {"results":[{"requestedSymbol":"PETR4","symbol":"PETR4","changed":false,"data":{
          "shortName":"PETR4","longName":"Petroleo Brasileiro SA Pfd","currency":"BRL",
          "regularMarketPrice":40.69,"regularMarketChange":0.6,"regularMarketChangePercent":1.5,
          "regularMarketTime":"2026-12-18T21:00:00.000Z","regularMarketPreviousClose":40.09}}],
         "requestedAt":"2026-12-20T15:42:08.127Z","took":0}
        """;

    public const string BrapiEmpty = """{"results":[],"requestedAt":"2026-12-20T15:42:08.127Z"}""";

    public static string Yahoo(string symbol, decimal price, decimal previous, string currency = "BRL", string name = "Ativo") => $$$"""
        {"chart":{"result":[{"meta":{"currency":"{{{currency}}}","symbol":"{{{symbol}}}","longName":"{{{name}}}",
          "regularMarketPrice":{{{price.ToString(System.Globalization.CultureInfo.InvariantCulture)}}},
          "chartPreviousClose":{{{previous.ToString(System.Globalization.CultureInfo.InvariantCulture)}}},
          "regularMarketTime":1797627600,"instrumentType":"EQUITY"}}],"error":null}}
        """;

    public static string Tickers(string symbol, string type, string subType) => $$$"""
        {"results":[{"symbol":"{{{symbol}}}","name":"x","assetType":"{{{type}}}","subType":"{{{subType}}}","exchange":"B3"},
                    {"symbol":"{{{symbol}}}F","name":"x","assetType":"stock","subType":"stock","exchange":"B3"}]}
        """;
}
