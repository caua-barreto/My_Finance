// =====================================================================
// CONFIGURAÇÃO DAS COTAÇÕES
//
// Valores na seção "Cotacoes" do configs.json (raiz do repositório).
// O token da brapi NÃO fica no arquivo: vem de user-secrets
//   dotnet user-secrets set "Cotacoes:BrapiToken" "<seu token>"
// ou da variável de ambiente Cotacoes__BrapiToken.
// =====================================================================

using Microsoft.Extensions.Options;
using MyFinance.Application.Common;

namespace MyFinance.Application.Quotes;

public class CotacoesOpcoes
{
    public const string Secao = "Cotacoes";

    public string BaseUrlBrapi { get; set; } = "https://brapi.dev";
    public string BaseUrlYahoo { get; set; } = "https://query1.finance.yahoo.com";
    /// <summary>Quanto tempo um preço é reaproveitado sem nova chamada. A brapi grátis atualiza a cada 30 min.</summary>
    public int CacheMinutos { get; set; } = 30;
    public int TimeoutSegundos { get; set; } = 10;
    /// <summary>Quando a cota restante da brapi cai até aqui, os pedidos passam para o Yahoo.</summary>
    public int ReservaMinimaBrapi { get; set; } = 30;
    /// <summary>Por quantos dias o último preço é guardado para quando todas as fontes falham.</summary>
    public int DiasParaGuardarUltimoPreco { get; set; } = 7;
    /// <summary>Vem de user-secrets ou de Cotacoes__BrapiToken. Sem token, só o Yahoo é usado.</summary>
    public string? BrapiToken { get; set; }
}

public class ValidarCotacoes : IValidateOptions<CotacoesOpcoes>
{
    public ValidateOptionsResult Validate(string? name, CotacoesOpcoes o)
    {
        var erros = new List<string>();
        if (!Uri.TryCreate(o.BaseUrlBrapi, UriKind.Absolute, out _)) erros.Add("Cotacoes.BaseUrlBrapi não é uma URL válida.");
        if (!Uri.TryCreate(o.BaseUrlYahoo, UriKind.Absolute, out _)) erros.Add("Cotacoes.BaseUrlYahoo não é uma URL válida.");
        if (o.CacheMinutos < 0) erros.Add("Cotacoes.CacheMinutos não pode ser negativo.");
        if (o.TimeoutSegundos is < 1 or > 120) erros.Add("Cotacoes.TimeoutSegundos precisa estar entre 1 e 120.");
        if (o.ReservaMinimaBrapi < 0) erros.Add("Cotacoes.ReservaMinimaBrapi não pode ser negativo.");
        if (o.DiasParaGuardarUltimoPreco < 0) erros.Add("Cotacoes.DiasParaGuardarUltimoPreco não pode ser negativo.");
        return ValidacaoDeOpcoes.Resultado(erros, "configs.json");
    }
}
