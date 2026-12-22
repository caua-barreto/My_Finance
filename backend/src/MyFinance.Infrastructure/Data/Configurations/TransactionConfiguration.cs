// =====================================================================
// TRANSACTION CONFIGURATION (tabela Transactions)
//
// O QUE FAZ: diz como a classe Transaction vira tabela.
// CAMADA:    Infrastructure (fala com o mundo de fora).
// USADO POR: AppDbContext
// =====================================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyFinance.Domain.Transactions;

namespace MyFinance.Infrastructure.Data.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        // As colunas nasceram em português e já existem no banco de quem usa o sistema.
        builder.Property(t => t.Source).HasColumnName("Origem");
        builder.Property(t => t.Fingerprint).HasColumnName("Impressao");

        // índice para achar duplicados rápido na importação de extratos
        builder.HasIndex(t => t.Fingerprint).HasDatabaseName("IX_Transactions_Impressao");
    }
}
