// =====================================================================
// BRAZILIAN TEXT PARSER TESTS (valores e datas no formato brasileiro)
// =====================================================================

using System.Text;
using MyFinance.Application.Common;

namespace MyFinance.Tests.Common;

public class BrazilianTextParserTests
{
    [Theory]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("-45,90", -45.90)]
    [InlineData("R$ 1.234,56", 1234.56)]
    [InlineData("1234.56", 1234.56)]
    [InlineData("1,234.56", 1234.56)]
    [InlineData("(45,90)", -45.90)]
    [InlineData("45,90 D", -45.90)]
    [InlineData("45,90-", -45.90)]
    [InlineData("1.000", 1000)]
    public void Reads_amounts_in_bank_formats(string text, double expected) =>
        Assert.Equal((decimal)expected, BrazilianTextParser.ParseAmount(text));

    [Theory]
    [InlineData("03/12/2026")]
    [InlineData("3/12/26")]
    [InlineData("2026-12-03")]
    [InlineData("20261203")]
    public void Reads_dates_in_common_formats(string text) =>
        Assert.Equal(new DateTime(2026, 12, 3), BrazilianTextParser.ParseDate(text));

    [Fact]
    public void Latin1_text_is_decoded_correctly() =>
        Assert.Equal("Condomínio", BrazilianTextParser.DecodeText(Encoding.Latin1.GetBytes("Condomínio")));
}
