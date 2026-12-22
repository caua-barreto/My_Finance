// =====================================================================
// SERVIÇO DE TRANSAÇÕES (receitas e despesas digitadas pela pessoa)
//
// O QUE FAZ: lista, cria, corrige e exclui transações.
// CAMADA:    Application (regra do sistema, sem HTTP).
// USADO POR: TransactionEndpoints
//
// Toda gravação recalcula o Fingerprint: é ele que evita duplicar o
// lançamento quando um extrato com a mesma compra for importado.
// =====================================================================

using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Abstractions;
using MyFinance.Application.Common;
using MyFinance.Application.Transactions.Dtos;
using MyFinance.Domain.Transactions;

namespace MyFinance.Application.Transactions;

public class TransactionService(IAppDbContext db)
{
    private const string ManualSource = "manual";

    public async Task<List<TransactionResponse>> ListAsync()
    {
        var transactions = await db.Transactions.OrderByDescending(t => t.Date).ToListAsync();
        return transactions.Select(TransactionResponse.From).ToList();
    }

    public async Task<TransactionResponse> CreateAsync(CreateTransactionRequest request)
    {
        var transaction = new Transaction { Source = ManualSource };
        Fill(transaction, request);

        db.Transactions.Add(transaction);
        await db.SaveChangesAsync(); // o banco gera o Id aqui
        return TransactionResponse.From(transaction);
    }

    public async Task<OperationResult<TransactionResponse>> UpdateAsync(int id, CreateTransactionRequest request)
    {
        var transaction = await db.Transactions.FindAsync(id);
        if (transaction is null) return OperationResult<TransactionResponse>.NotFound();
        if (request.Amount <= 0) return OperationResult<TransactionResponse>.Invalid("O valor precisa ser maior que zero.");

        Fill(transaction, request);
        await db.SaveChangesAsync();
        return OperationResult<TransactionResponse>.Success(TransactionResponse.From(transaction));
    }

    /// <summary>false quando a transação não existe.</summary>
    public async Task<bool> DeleteAsync(int id)
    {
        var transaction = await db.Transactions.FindAsync(id);
        if (transaction is null) return false;
        db.Transactions.Remove(transaction);
        await db.SaveChangesAsync();
        return true;
    }

    private static void Fill(Transaction transaction, CreateTransactionRequest request)
    {
        transaction.Description = request.Description;
        transaction.Amount = request.Amount;
        transaction.Date = request.Date;
        transaction.Type = request.Type;
        transaction.Category = request.Category;
        transaction.Fingerprint = TransactionFingerprint.Compute(request.Date, request.Amount, request.Description);
    }
}
