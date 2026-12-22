// =====================================================================
// PROPOSAL APPLIER TESTS (tudo ou nada ao gravar)
// =====================================================================

using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Proposals;
using MyFinance.Application.Proposals.Dtos;
using MyFinance.Domain.Transactions;
using MyFinance.Infrastructure.Data;
using MyFinance.Tests.Support;

namespace MyFinance.Tests.Proposals;

public class ProposalApplierTests
{
    [Fact]
    public async Task Batch_with_one_error_saves_nothing()
    {
        await using var db = await TestDatabase.CreateAsync();
        var applier = new ProposalApplier(db, new FixedClock());
        List<Proposal> batch =
        [
            new(ProposalActions.Create, ProposalEntities.Transaction, null, new("Mercado", 100, new DateTime(2026, 12, 1), TransactionType.Expense, "Mercado"), null, null),
            new(ProposalActions.Create, ProposalEntities.Transaction, null, new("Futuro", 100, new DateTime(2027, 1, 1), TransactionType.Expense, "Mercado"), null, null),
            new(ProposalActions.Delete, ProposalEntities.Transaction, 999, null, null, null),
        ];

        var errors = await applier.ValidateAsync(batch, default);

        Assert.Equal([1, 2], errors.Select(e => e.Index));
        Assert.Empty(await db.Transactions.ToListAsync());
    }

    [Fact]
    public async Task Update_changes_only_sent_fields_and_recomputes_the_fingerprint()
    {
        await using var db = await TestDatabase.CreateAsync();
        var t = TestDatabase.Transaction("iFood", 45, new DateTime(2026, 12, 3), "Alimentação fora");
        db.Transactions.Add(t);
        await db.SaveChangesAsync();
        var applier = new ProposalApplier(db, new FixedClock());
        List<Proposal> batch = [new(ProposalActions.Update, ProposalEntities.Transaction, t.Id, new(null, 54, null, null, null), null, null)];

        Assert.Empty(await applier.ValidateAsync(batch, default));
        await applier.ApplyAsync(batch, default);

        var saved = await db.Transactions.AsNoTracking().SingleAsync();
        Assert.Equal((54m, "iFood", "Alimentação fora"), (saved.Amount, saved.Description, saved.Category));
        Assert.Equal(TransactionFingerprint.Compute(saved.Date, 54, "iFood"), saved.Fingerprint);
    }
}
