using System.ComponentModel;
using MyFinance.Domain.Transactions;

namespace MyFinance.Application.Transactions.Dtos;

// Criando uma transação
public record CreateTransactionRequest
(
    [property: Description("Texto livre, ex.: 'Supermercado'.")] string? Description,
    [property: Description("Valor positivo, em reais.")] decimal Amount,
    [property: Description("Data e hora no formato ISO, ex.: 2026-12-19T12:00:00.")] DateTime Date,
    [property: Description("1 = receita, 2 = despesa.")] TransactionType Type,
    [property: Description("Categoria, ex.: 'Alimentação'. Agrupa os gastos no gráfico e na IA.")] string? Category
);

// O que a API devolve. "origem" e "impressao" são nomes do contrato com o frontend.
public record TransactionResponse
{
    public int Id { get; init; }
    public string? Description { get; init; }
    public decimal Amount { get; init; }
    public DateTime Date { get; init; }
    public TransactionType Type { get; init; }
    public string? Category { get; init; }

    /// <summary>De onde veio: manual, chat ou importacao (auditoria).</summary>
    public string? Origem { get; init; }

    /// <summary>Hash de data + valor + descrição normalizada: detecta duplicados na importação.</summary>
    public string? Impressao { get; init; }

    public static TransactionResponse From(Transaction t) => new()
    {
        Id = t.Id, Description = t.Description, Amount = t.Amount, Date = t.Date,
        Type = t.Type, Category = t.Category, Origem = t.Origem, Impressao = t.Impressao,
    };
}
