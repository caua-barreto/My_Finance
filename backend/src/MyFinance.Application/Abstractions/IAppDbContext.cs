// =====================================================================
// O BANCO, VISTO PELA CAMADA APPLICATION
//
// Os serviços dependem desta interface, não do SQLite. Quem a implementa
// é o AppDbContext, na camada Infrastructure.
//
// LEGENDA:
//   DbSet    = uma tabela, consultada como se fosse uma lista
//   Database = usado só para abrir transações do banco (tudo ou nada)
// =====================================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using MyFinance.Domain.Incomes;
using MyFinance.Domain.Investments;
using MyFinance.Domain.Transactions;

namespace MyFinance.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Transaction> Transactions { get; }
    DbSet<Income> Incomes { get; }
    DbSet<Investment> Investments { get; }
    DbSet<Equity> Equities { get; }
    DbSet<FixedIncome> FixedIncomes { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
