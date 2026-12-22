using Microsoft.EntityFrameworkCore;

using MyFinance.API.Features;

namespace MyFinance.API.Data;

// App Db Context é a ponte entre o C# e o meu banco SQLITE ( myfinance.db )


// Estamos usando DbContext (Herdando uma propriedade do Entity Framework) 

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // cada dbset é uma coleção que pode ser tratada como uma lista.
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Income> Incomes => Set<Income>();
    public DbSet<Investment> Investments => Set<Investment>();
    public DbSet<Equity> Equities => Set<Equity>();
    public DbSet<FixedIncome> FixedIncomes => Set<FixedIncome>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // índice para achar duplicados rápido na importação de extratos
        modelBuilder.Entity<Transaction>().HasIndex(t => t.Impressao);
    }
}