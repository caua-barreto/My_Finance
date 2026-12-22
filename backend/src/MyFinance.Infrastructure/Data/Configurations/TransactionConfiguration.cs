// =====================================================================
// TABELA Transactions
// =====================================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyFinance.Domain.Transactions;

namespace MyFinance.Infrastructure.Data.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        // índice para achar duplicados rápido na importação de extratos
        builder.HasIndex(t => t.Impressao);
    }
}
