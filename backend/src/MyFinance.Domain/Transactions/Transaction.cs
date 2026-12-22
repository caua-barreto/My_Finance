// =====================================================================
// TRANSACTION (transação)
//
// O QUE FAZ: uma receita ou despesa. Vira uma linha da tabela Transactions.
// CAMADA:    Domain (regra pura: não conhece banco, HTTP nem IA).
// USADO POR: quase tudo: telas, importação, chat e análises da IA
//
// LEGENDA:
//   Type        = 1 receita (Income), 2 despesa (Expense)
//   Source      = de onde veio: manual, chat ou importacao
//   Fingerprint = "RG" da transação, usado para achar duplicadas
// =====================================================================

namespace MyFinance.Domain.Transactions;

public enum TransactionType
{
    Income = 1,
    Expense = 2,
}

public class Transaction
{
    public int Id { get; set; }
    public string? Description { get; set; }
    public decimal Amount { get; set; }
    public DateTime Date { get; set; }
    public TransactionType Type { get; set; }
    public string? Category { get; set; }

    /// <summary>De onde veio: manual, chat ou importacao (auditoria).</summary>
    public string? Source { get; set; }

    /// <summary>Hash de data + valor + descrição normalizada: detecta duplicados na importação.</summary>
    public string? Fingerprint { get; set; }
}
