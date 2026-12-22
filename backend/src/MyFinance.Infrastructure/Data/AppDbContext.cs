// =====================================================================
// APP DB CONTEXT: a ponte entre o C# e o banco SQLite (myfinance.db)
//
// CAMADA:    Infrastructure (é aqui que o SQLite aparece).
// USADO POR: toda a Application, pela interface IAppDbContext.
//
// O mapeamento de cada tabela fica em Data/Configurations.
// =====================================================================

using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Abstractions;
using MyFinance.Domain.Incomes;
using MyFinance.Domain.Investments;
using MyFinance.Domain.Transactions;

namespace MyFinance.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    // cada DbSet é uma tabela, tratada como uma lista
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Income> Incomes => Set<Income>();
    public DbSet<Investment> Investments => Set<Investment>();
    public DbSet<Equity> Equities => Set<Equity>();
    public DbSet<FixedIncome> FixedIncomes => Set<FixedIncome>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
