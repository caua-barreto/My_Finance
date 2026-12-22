using System.ComponentModel;

namespace MyFinance.Application.Portfolio.Dtos;

public record ItemDaCarteira(
    int Id,
    [property: Description("Nome exibido: o ticker ou o nome do título.")] string Nome,
    string? Ticker,
    [property: Description("Ações, Fundos imobiliários, ETFs, Internacional ou Renda fixa.")] string Classe,
    decimal Quantidade,
    decimal PrecoMedio,
    [property: Description("Quantidade × preço médio.")] decimal Investido,
    [property: Description("Preço atual em reais; nulo na renda fixa ou sem cotação.")] decimal? PrecoAtual,
    [property: Description("Valor de hoje em reais.")] decimal Atual,
    [property: Description("Rentabilidade em %, sobre o investido.")] decimal Rendimento,
    [property: Description("brapi, yahoo, valor aplicado ou sem cotação.")] string Fonte,
    DateTimeOffset? Horario,
    [property: Description("true quando o preço não é o atual.")] bool Desatualizada);
