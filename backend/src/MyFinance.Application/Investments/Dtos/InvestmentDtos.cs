// =====================================================================
// INVESTMENT DTOS (dados que entram e saem das rotas de investimentos)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: InvestmentService, InvestmentEndpoints, ProposalApplier
// =====================================================================

using System.ComponentModel;
using MyFinance.Domain.Investments;

namespace MyFinance.Application.Investments.Dtos;

// criando um investimento de renda variável
public record CreateEquityRequest
(
    [property: Description("Código do ativo, ex.: PETR4. Obrigatório.")] string? Ticker,
    [property: Description("Quantidade de cotas ou ações.")] int Quantity,
    [property: Description("Preço médio de compra, em reais.")] decimal AveragePrice,
    [property: Description("Data da compra.")] DateTime Date
);

// Criando um investimento de renda fixa
public record CreateFixedIncomeRequest
(
    string? Ticker,
    int Quantity,
    decimal AveragePrice,
    DateTime Date,
    [property: Description("Taxa prefixada, em % ao ano (se houver).")] decimal? PrefixRate,
    [property: Description("Percentual do indexador, ex.: 110 para 110% do CDI (se houver).")] decimal? PosfixRate,
    [property: Description("Data de vencimento do título.")] DateTime LastDate // quando o título vence
);

// Corrigindo um investimento: só os campos enviados mudam
public record UpdateInvestmentRequest
(
    [property: Description("Nova quantidade (opcional).")] int? Quantity,
    [property: Description("Novo preço médio, em reais (opcional).")] decimal? AveragePrice,
    [property: Description("Nova data da compra (opcional).")] DateTime? Date,
    [property: Description("Novo ticker ou nome do título (opcional).")] string? Ticker
);

// O que a API devolve: campos comuns a todo investimento
public record InvestmentResponse
{
    public int Id { get; init; }
    public int Quantity { get; init; }
    public decimal AveragePrice { get; init; }
    public DateTime Date { get; init; }
    public InvestmentType Type { get; init; }
    public string? Ticker { get; init; }

    /// <summary>Converte para o tipo certo: renda fixa leva também as taxas e o vencimento.</summary>
    public static InvestmentResponse From(Investment i) => i switch
    {
        FixedIncome f => new FixedIncomeResponse
        {
            Id = f.Id, Quantity = f.Quantity, AveragePrice = f.AveragePrice, Date = f.Date, Type = f.Type, Ticker = f.Ticker,
            PrefixRate = f.PrefixRate, LastDate = f.LastDate, PosfixRate = f.PosfixRate,
        },
        _ => new EquityResponse
        {
            Id = i.Id, Quantity = i.Quantity, AveragePrice = i.AveragePrice, Date = i.Date, Type = i.Type, Ticker = i.Ticker,
        },
    };
}

public record EquityResponse : InvestmentResponse;

public record FixedIncomeResponse : InvestmentResponse
{
    public decimal? PrefixRate { get; init; }
    public DateTime LastDate { get; init; }
    public decimal? PosfixRate { get; init; }
}
