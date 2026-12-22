// =====================================================================
// PREPARAÇÃO DO BANCO (roda uma vez, na partida da API)
//
// 1. Aplica as migrations que faltam (só acrescentam colunas e índices).
// 2. Preenche a Impressao das transações antigas, para a importação
//    conseguir reconhecer lançamentos que já estão no banco.
// =====================================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyFinance.Domain.Transactions;

namespace MyFinance.Infrastructure.Data;

public static class PreparacaoDoBanco
{
    public static async Task PrepararAsync(IServiceProvider servicos)
    {
        using var escopo = servicos.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        var log = escopo.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();

        await db.Database.MigrateAsync();

        var semImpressao = await db.Transactions.Where(t => t.Impressao == null).ToListAsync();
        foreach (var t in semImpressao)
            t.Impressao = Impressao.Calcular(t.Date, t.Amount, t.Description);
        if (semImpressao.Count > 0)
        {
            await db.SaveChangesAsync();
            log.LogInformation("Impressão calculada para {Quantidade} transações antigas.", semImpressao.Count);
        }
    }
}
