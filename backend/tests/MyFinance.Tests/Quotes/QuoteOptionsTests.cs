// =====================================================================
// QUOTE OPTIONS TESTS (configuração das cotações)
// =====================================================================

using MyFinance.Application.Quotes;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.Quotes;

public class QuoteOptionsTests
{
    [Fact]
    public void Real_configs_json_quote_section_is_valid()
    {
        var options = TestConfiguration.Read<QuoteOptions>(QuoteOptions.SectionName);
        Assert.True(new QuoteOptionsValidator().Validate(null, options).Succeeded);
        Assert.Null(options.BrapiToken); // o token nunca fica no arquivo
        Assert.Equal(30, options.CacheMinutes);
    }

    [Fact]
    public void Invalid_values_are_rejected()
    {
        var result = new QuoteOptionsValidator().Validate(null, new QuoteOptions { BaseUrlBrapi = "nao-e-url", TimeoutSeconds = 0 });
        Assert.True(result.Failed);
        Assert.Contains("BaseUrlBrapi", result.FailureMessage);
    }
}
