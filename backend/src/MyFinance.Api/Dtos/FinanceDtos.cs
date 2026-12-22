// Objetivo (DTOS = Data Transference Objects )

// Vamos configurar os JSON que serão expostos do banco de dados

using System.ComponentModel;
using MyFinance.API.Features;

namespace MyFinance.API.Dtos;

// Criando uma transação
public record CreateTransactionRequest
(
    [property: Description("Texto livre, ex.: 'Supermercado'.")] string? Description,
    [property: Description("Valor positivo, em reais.")] decimal Amount,
    [property: Description("Data e hora no formato ISO, ex.: 2026-12-19T12:00:00.")] DateTime Date,
    [property: Description("1 = receita, 2 = despesa.")] TransactionType Type,
    [property: Description("Categoria, ex.: 'Alimentação'. Agrupa os gastos no gráfico e na IA.")] string? Category
);

// Corrigindo um investimento: só os campos enviados mudam
public record UpdateInvestmentRequest
(
    [property: Description("Nova quantidade (opcional).")] int? Quantity,
    [property: Description("Novo preço médio, em reais (opcional).")] decimal? AveragePrice,
    [property: Description("Nova data da compra (opcional).")] DateTime? Date,
    [property: Description("Novo ticker ou nome do título (opcional).")] string? Ticker
);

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



/// <summary>Cada campo é null quando a fonte falhou e não há valor anterior. IPCA e IGP-M: acumulado em 12 meses (%).</summary>
public record IndicatorsResponse(decimal? Dolar, decimal? Selic, decimal? Ipca, decimal? Igpm);