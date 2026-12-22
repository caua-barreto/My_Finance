namespace MyFinance.Domain.Transactions;

public enum TransactionType
{
    Income = 1,
    Expense = 2
}

// transações ( ou seja, o que a IA vai ler a alimentar o banco de dados)
public class Transaction
{
    public int Id {get; set;}
    public string? Description {get; set;} // get--> valor pode ser lido // set --> pode ser alterado
    public decimal Amount {get; set;}
    public DateTime Date {get; set;}
    public TransactionType Type {get; set;}
    public string? Category {get; set;}

    /// <summary>De onde veio: manual, chat ou importacao (auditoria).</summary>
    public string? Origem {get; set;}

    /// <summary>Hash de data + valor + descrição normalizada: detecta duplicados na importação.</summary>
    public string? Impressao {get; set;}
}
