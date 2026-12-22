// =====================================================================
// TEST DATABASE (banco SQLite em memória)
// =====================================================================

using Microsoft.EntityFrameworkCore;
using MyFinance.Domain.Transactions;
using MyFinance.Infrastructure.Data;

namespace MyFinance.Tests.Support;

public static class TestDatabase
{
    public static async Task<AppDbContext> CreateAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    public static Transaction Transaction(string description, decimal amount, DateTime date, string category = "Mercado",
        TransactionType type = TransactionType.Expense) => new()
    {
        Description = description, Amount = amount, Date = date, Category = category, Type = type,
        Fingerprint = TransactionFingerprint.Compute(date, amount, description),
    };
}
