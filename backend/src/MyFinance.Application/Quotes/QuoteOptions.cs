// =====================================================================
// QUOTE OPTIONS (configuração das cotações)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: QuoteService e as fontes de preço
//
// Valores na seção "Cotacoes" do configs.json (raiz do repositório).
// O token da brapi NÃO fica no arquivo: vem de user-secrets
//   dotnet user-secrets set "Cotacoes:BrapiToken" "<seu token>"
// ou da variável de ambiente Cotacoes__BrapiToken.
// =====================================================================

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MyFinance.Application.Common;

namespace MyFinance.Application.Quotes;

public class QuoteOptions
{
    public const string SectionName = "Cotacoes";

    public string BaseUrlBrapi { get; set; } = "https://brapi.dev";
    public string BaseUrlYahoo { get; set; } = "https://query1.finance.yahoo.com";
    /// <summary>Quanto tempo um preço é reaproveitado sem nova chamada. A brapi grátis atualiza a cada 30 min.</summary>
    [ConfigurationKeyName("CacheMinutos")]
    public int CacheMinutes { get; set; } = 30;
    [ConfigurationKeyName("TimeoutSegundos")]
    public int TimeoutSeconds { get; set; } = 10;
    /// <summary>Quando a cota restante da brapi cai até aqui, os pedidos passam para o Yahoo.</summary>
    [ConfigurationKeyName("ReservaMinimaBrapi")]
    public int BrapiMinimumReserve { get; set; } = 30;
    /// <summary>Por quantos dias o último preço é guardado para quando todas as fontes falham.</summary>
    [ConfigurationKeyName("DiasParaGuardarUltimoPreco")]
    public int LastPriceRetentionDays { get; set; } = 7;
    /// <summary>Vem de user-secrets ou de Cotacoes__BrapiToken. Sem token, só o Yahoo é usado.</summary>
    public string? BrapiToken { get; set; }
}

public class QuoteOptionsValidator : IValidateOptions<QuoteOptions>
{
    public ValidateOptionsResult Validate(string? name, QuoteOptions o)
    {
        var errors = new List<string>();
        if (!Uri.TryCreate(o.BaseUrlBrapi, UriKind.Absolute, out _)) errors.Add("Cotacoes.BaseUrlBrapi não é uma URL válida.");
        if (!Uri.TryCreate(o.BaseUrlYahoo, UriKind.Absolute, out _)) errors.Add("Cotacoes.BaseUrlYahoo não é uma URL válida.");
        if (o.CacheMinutes < 0) errors.Add("Cotacoes.CacheMinutos não pode ser negativo.");
        if (o.TimeoutSeconds is < 1 or > 120) errors.Add("Cotacoes.TimeoutSegundos precisa estar entre 1 e 120.");
        if (o.BrapiMinimumReserve < 0) errors.Add("Cotacoes.ReservaMinimaBrapi não pode ser negativo.");
        if (o.LastPriceRetentionDays < 0) errors.Add("Cotacoes.DiasParaGuardarUltimoPreco não pode ser negativo.");
        return OptionsValidation.Result(errors, "configs.json");
    }
}
