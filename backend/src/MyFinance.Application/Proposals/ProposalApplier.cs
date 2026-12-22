// =====================================================================
// PROPOSAL APPLIER (aplicador de propostas)
//
// O QUE FAZ: grava no banco as mudanças que a pessoa confirmou na tela.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: ProposalEndpoints
//
// FLUXO:
//   propostas ─► valida TODAS ─► alguma falhou? ─► sim: devolve os erros, não grava nada
//                                              └─► não: grava tudo numa única transação
//
// É o único caminho pelo qual o chat e a importação mudam dados.
// =====================================================================

using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Abstractions;
using MyFinance.Application.Investments.Dtos;
using MyFinance.Application.Proposals.Dtos;
using MyFinance.Application.Transactions.Dtos;
using MyFinance.Domain.Investments;
using MyFinance.Domain.Transactions;

namespace MyFinance.Application.Proposals;

public class ProposalApplier(IAppDbContext db, TimeProvider clock)
{
    public const int MaxPerBatch = 200;

    /// <summary>Erros por item; lista vazia quando dá para aplicar tudo.</summary>
    public async Task<List<ProposalError>> ValidateAsync(IReadOnlyList<Proposal> proposals, CancellationToken ct)
    {
        var errors = new List<ProposalError>();
        if (proposals.Count == 0) errors.Add(new(-1, "Nenhuma proposta enviada."));
        if (proposals.Count > MaxPerBatch) errors.Add(new(-1, $"No máximo {MaxPerBatch} propostas por vez."));
        if (errors.Count > 0) return errors;

        var tomorrow = clock.GetLocalNow().Date.AddDays(1);
        for (var i = 0; i < proposals.Count; i++)
        {
            var p = proposals[i];
            string? error = (p.Entity, p.Action) switch
            {
                (ProposalEntities.Transaction, ProposalActions.Create) => ValidateTransaction(p.Transaction, isComplete: true, tomorrow),
                (ProposalEntities.Transaction, ProposalActions.Update) => await CheckTransactionExistsAsync(p.Id, ct) ?? ValidateTransaction(p.Transaction, isComplete: false, tomorrow),
                (ProposalEntities.Transaction, ProposalActions.Delete) => await CheckTransactionExistsAsync(p.Id, ct),
                (ProposalEntities.Investment, ProposalActions.Create) => ValidateInvestment(p.Investment, isComplete: true),
                (ProposalEntities.Investment, ProposalActions.Update) => await CheckInvestmentExistsAsync(p.Id, ct) ?? ValidateInvestment(p.Investment, isComplete: false),
                (ProposalEntities.Investment, ProposalActions.Delete) => await CheckInvestmentExistsAsync(p.Id, ct),
                _ => $"Ação '{p.Action}' em '{p.Entity}' não é aceita.",
            };
            if (error is not null) errors.Add(new(i, error));
        }
        return errors;
    }

    /// <summary>Grava tudo de uma vez. Chame só depois de ValidateAsync sem erros.</summary>
    public async Task<ApplyProposalsResult> ApplyAsync(IReadOnlyList<Proposal> proposals, CancellationToken ct)
    {
        // As entidades só viram DTO depois do SaveChanges, quando o banco já gerou os ids.
        List<Transaction> savedTransactions = [];
        List<int> deletedTransactions = [];
        List<Investment> savedInvestments = [];
        List<int> deletedInvestments = [];
        await using var dbTransaction = await db.Database.BeginTransactionAsync(ct);

        foreach (var p in proposals)
        {
            var source = p.Source is "chat" or "importacao" ? p.Source : "chat";
            switch (p.Entity, p.Action)
            {
                case (ProposalEntities.Transaction, ProposalActions.Create):
                {
                    var d = p.Transaction!;
                    var t = new Transaction
                    {
                        Description = d.Description?.Trim(),
                        Amount = Math.Abs(d.Amount!.Value),
                        Date = d.Date!.Value,
                        Type = d.Type!.Value,
                        Category = d.Category!.Trim(),
                        Source = source,
                    };
                    t.Fingerprint = TransactionFingerprint.Compute(t.Date, t.Amount, t.Description);
                    db.Transactions.Add(t);
                    savedTransactions.Add(t);
                    break;
                }
                case (ProposalEntities.Transaction, ProposalActions.Update):
                {
                    var t = (await db.Transactions.FindAsync([p.Id!.Value], ct))!;
                    var d = p.Transaction!;
                    if (d.Description is not null) t.Description = d.Description.Trim();
                    if (d.Amount is { } v) t.Amount = Math.Abs(v);
                    if (d.Date is { } dt) t.Date = dt;
                    if (d.Type is { } tp) t.Type = tp;
                    if (!string.IsNullOrWhiteSpace(d.Category)) t.Category = d.Category.Trim();
                    t.Fingerprint = TransactionFingerprint.Compute(t.Date, t.Amount, t.Description);
                    savedTransactions.Add(t);
                    break;
                }
                case (ProposalEntities.Transaction, ProposalActions.Delete):
                    db.Transactions.Remove((await db.Transactions.FindAsync([p.Id!.Value], ct))!);
                    deletedTransactions.Add(p.Id.Value);
                    break;
                case (ProposalEntities.Investment, ProposalActions.Create):
                {
                    var d = p.Investment!;
                    var e = new Equity
                    {
                        Ticker = TickerRules.Normalize(d.Ticker!),
                        Quantity = d.Quantity!.Value,
                        AveragePrice = d.AveragePrice!.Value,
                        Date = d.Date ?? clock.GetLocalNow().DateTime,
                        Type = InvestmentType.Equity,
                    };
                    db.Equities.Add(e);
                    savedInvestments.Add(e);
                    break;
                }
                case (ProposalEntities.Investment, ProposalActions.Update):
                {
                    var i = (await db.Investments.FindAsync([p.Id!.Value], ct))!;
                    var d = p.Investment!;
                    if (d.Quantity is { } q) i.Quantity = q;
                    if (d.AveragePrice is { } pm) i.AveragePrice = pm;
                    if (d.Date is { } dt) i.Date = dt;
                    if (!string.IsNullOrWhiteSpace(d.Ticker)) i.Ticker = TickerRules.Normalize(d.Ticker);
                    savedInvestments.Add(i);
                    break;
                }
                case (ProposalEntities.Investment, ProposalActions.Delete):
                    db.Investments.Remove((await db.Investments.FindAsync([p.Id!.Value], ct))!);
                    deletedInvestments.Add(p.Id.Value);
                    break;
            }
        }

        await db.SaveChangesAsync(ct);
        await dbTransaction.CommitAsync(ct);
        return new(
            savedTransactions.Select(TransactionResponse.From).ToList(), deletedTransactions,
            savedInvestments.Select(InvestmentResponse.From).ToList(), deletedInvestments);
    }

    private static string? ValidateTransaction(TransactionData? d, bool isComplete, DateTime tomorrow)
    {
        if (d is null) return "Faltaram os dados da transação.";
        if (isComplete && (d.Amount is null || d.Date is null || d.Type is null || string.IsNullOrWhiteSpace(d.Category)))
            return "Para criar, informe valor, data, tipo (receita ou despesa) e categoria.";
        if (d.Amount is { } v && v == 0) return "O valor não pode ser zero.";
        if (d.Date is { } dt && dt >= tomorrow) return "A data não pode ser no futuro.";
        if (d.Date is { } old && old.Year < 1990) return "A data parece errada.";
        if (d.Type is { } t && !Enum.IsDefined(t)) return "Tipo deve ser 1 (receita) ou 2 (despesa).";
        if (d.Description?.Length > 200) return "A descrição passa de 200 caracteres.";
        return null;
    }

    private static string? ValidateInvestment(InvestmentData? d, bool isComplete)
    {
        if (d is null) return "Faltaram os dados do investimento.";
        if (isComplete && (string.IsNullOrWhiteSpace(d.Ticker) || d.Quantity is null || d.AveragePrice is null))
            return "Para criar, informe ticker, quantidade e preço médio.";
        if (isComplete && !TickerRules.IsB3(TickerRules.Normalize(d.Ticker!)) && !TickerRules.IsCurrency(TickerRules.Normalize(d.Ticker!)))
            return "Pelo chat só dá para criar ações, FIIs, ETFs e BDRs da B3 ou moedas.";
        if (d.Quantity is <= 0) return "A quantidade precisa ser maior que zero.";
        if (d.AveragePrice is <= 0) return "O preço médio precisa ser maior que zero.";
        return null;
    }

    private async Task<string?> CheckTransactionExistsAsync(int? id, CancellationToken ct) =>
        id is { } i && await db.Transactions.AnyAsync(t => t.Id == i, ct) ? null : $"Transação {id} não existe.";

    private async Task<string?> CheckInvestmentExistsAsync(int? id, CancellationToken ct) =>
        id is { } i && await db.Investments.AnyAsync(t => t.Id == i, ct) ? null : $"Investimento {id} não existe.";
}
