// Objetivo (DTOS = Data Transference Objects )

// Vamos configurar os JSON que serão expostos do banco de dados

using MyFinance.API.Features;

namespace MyFinance.API.Dtos;

// Criando uma transação
public record CreateTransactionRequest
(
    string? Description,
    decimal Amount,
    DateTime Date,
    TransactionType Type,
    string? Category
);

// Criando uma fonte de renda
public record CreateIncomeRequest
(
    decimal MonthlyIncome,
    string? GoalsDescription
);

// criando um investimento de renda variável
public record CreateEquityRequest
(
    string? Ticker,
    int Quantity,
    decimal AveragePrice,
    DateTime Date
);

// Criando um investimento de renda fixa
public record CreateFixedIncomeRequest
(
    string? Ticker,
    int Quantity,
    decimal AveragePrice,
    DateTime Date,
    decimal? PrefixRate,
    decimal? PosfixRate,
    DateTime LastDate // quando o título vence
);



public record IndicatorsResponse(decimal Dolar, decimal Selic, decimal Ipca, decimal Igpm);