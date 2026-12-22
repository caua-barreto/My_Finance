// =====================================================================
// DATABASE INITIALIZER (preparação do banco: roda uma vez, na partida da API)
//
// CAMADA:    Infrastructure (fala com o mundo de fora).
// USADO POR: Program.cs
//
// 1. Aplica as migrations que faltam (só acrescentam colunas e índices).
// 2. Preenche o Fingerprint das transações antigas, para a importação
//    conseguir reconhecer lançamentos que já estão no banco.
// =====================================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyFinance.Domain.Transactions;

namespace MyFinance.Infrastructure.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var log = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();

        await db.Database.MigrateAsync();

        var missingFingerprint = await db.Transactions.Where(t => t.Fingerprint == null).ToListAsync();
        foreach (var t in missingFingerprint)
            t.Fingerprint = TransactionFingerprint.Compute(t.Date, t.Amount, t.Description);
        if (missingFingerprint.Count > 0)
        {
            await db.SaveChangesAsync();
            log.LogInformation("Impressão calculada para {Quantidade} transações antigas.", missingFingerprint.Count);
        }
    }
}
