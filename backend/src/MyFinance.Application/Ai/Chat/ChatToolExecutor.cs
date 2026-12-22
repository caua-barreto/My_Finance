// =====================================================================
// CHAT TOOL EXECUTOR (executor das ferramentas do chat)
//
// O QUE FAZ: atende os pedidos que o modelo faz durante a conversa.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: ChatAgent
//
// DOIS TIPOS DE FERRAMENTA:
//   LEITURA  (buscar_transacoes, listar_investimentos) ─► consulta o banco
//   PROPOSTA (propor_*) ─► só guarda uma Proposal, nada é gravado
//
// A tela mostra cada proposta num cartão; só o clique em Confirmar chama
// POST /api/propostas/aplicar, que valida e grava.
//
// Erros voltam ao modelo como {"erro": ...} para ele corrigir ou perguntar
// à pessoa; nunca derrubam a conversa.
//
// Os nomes das ferramentas, dos argumentos e dos campos devolvidos fazem parte
// do que o modelo lê, por isso ficam em português.
// =====================================================================

using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Abstractions;
using MyFinance.Application.Common;
using MyFinance.Application.Proposals.Dtos;
using MyFinance.Domain.Investments;
using MyFinance.Domain.Transactions;

namespace MyFinance.Application.Ai.Chat;

public class ChatToolExecutor(IAppDbContext db)
{
    public const int MaxProposals = 20;
    private const int MaxResults = 30;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<string> ExecuteAsync(ToolCall call, List<Proposal> proposals, DateOnly today, CancellationToken ct)
    {
        JsonElement a;
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(call.Arguments) ? "{}" : call.Arguments);
            a = doc.RootElement.Clone();
        }
        catch (JsonException) { return Error("Argumentos em JSON inválido."); }
        if (a.ValueKind != JsonValueKind.Object) return Error("Argumentos devem ser um objeto.");

        if (call.Name.StartsWith("propor_") && proposals.Count >= MaxProposals)
            return Error($"Limite de {MaxProposals} propostas por resposta atingido.");

        return call.Name switch
        {
            "buscar_transacoes" => await SearchTransactionsAsync(a, ct),
            "listar_investimentos" => await ListInvestmentsAsync(ct),
            "propor_lancamento" => ProposeTransaction(a, proposals, today),
            "propor_investimento" => ProposeInvestment(a, proposals, today),
            "propor_correcao" => await ProposeCorrectionAsync(a, proposals, today, ct),
            "propor_exclusao" => await ProposeDeletionAsync(a, proposals, ct),
            _ => Error($"Ferramenta '{call.Name}' não existe."),
        };
    }

    private async Task<string> SearchTransactionsAsync(JsonElement a, CancellationToken ct)
    {
        var query = db.Transactions.AsNoTracking().AsQueryable();
        if (DateArgument(a, "de") is { } start) query = query.Where(t => t.Date >= start);
        if (DateArgument(a, "ate") is { } end) { var endExclusive = end.AddDays(1); query = query.Where(t => t.Date < endExclusive); }
        if (TextArgument(a, "tipo") is { } type && ParseType(type) is { } tp) query = query.Where(t => t.Type == tp);
        if (NumberArgument(a, "valor") is { } amount) { var v = Math.Abs(amount); query = query.Where(t => t.Amount == v); }

        // filtros de texto em memória: o SQLite não compara sem acento
        var list = await query.OrderByDescending(t => t.Date).Take(2000).ToListAsync(ct);
        if (TextArgument(a, "categoria") is { } cat)
        {
            var c = TransactionFingerprint.Normalize(cat);
            list = list.Where(t => TransactionFingerprint.Normalize(t.Category).Contains(c)).ToList();
        }
        if (TextArgument(a, "texto") is { } txt)
        {
            var c = TransactionFingerprint.Normalize(txt);
            list = list.Where(t => TransactionFingerprint.Normalize(t.Description).Contains(c)).ToList();
        }

        var matches = list.Take(MaxResults).Select(t => new
        {
            id = t.Id, data = t.Date.ToString("yyyy-MM-dd"), descricao = t.Description, valor = t.Amount,
            tipo = t.Type == TransactionType.Income ? "receita" : "despesa", categoria = t.Category,
        });
        return JsonSerializer.Serialize(new { total = list.Count, mostrando = Math.Min(list.Count, MaxResults), transacoes = matches }, Json);
    }

    private async Task<string> ListInvestmentsAsync(CancellationToken ct)
    {
        var list = await db.Investments.AsNoTracking().OrderBy(i => i.Ticker).ToListAsync(ct);
        return JsonSerializer.Serialize(new
        {
            investimentos = list.Select(i => new
            {
                id = i.Id, ticker = i.Ticker, quantidade = i.Quantity, precoMedio = i.AveragePrice,
                data = i.Date.ToString("yyyy-MM-dd"), tipo = i is Equity ? "renda variável" : "renda fixa",
            }),
        }, Json);
    }

    private static string ProposeTransaction(JsonElement a, List<Proposal> proposals, DateOnly today)
    {
        var description = TextArgument(a, "descricao");
        var amount = NumberArgument(a, "valor");
        var date = DateArgument(a, "data");
        var type = ParseType(TextArgument(a, "tipo") ?? "despesa");
        var category = TextArgument(a, "categoria");
        if (description is null || amount is null or 0 || date is null || type is null || category is null)
            return Error("Faltam campos: descricao, valor, data (AAAA-MM-DD), tipo (receita ou despesa) e categoria. Pergunte à pessoa o que faltar.");
        if (DateOnly.FromDateTime(date.Value) > today) return Error("A data não pode ser futura.");

        proposals.Add(new(ProposalActions.Create, ProposalEntities.Transaction, null,
            new TransactionData(description, Math.Abs(amount.Value), date, type, category), null,
            TextArgument(a, "motivo"), Source: "chat"));
        return Ok();
    }

    private static string ProposeInvestment(JsonElement a, List<Proposal> proposals, DateOnly today)
    {
        var ticker = TextArgument(a, "ticker");
        var quantity = NumberArgument(a, "quantidade");
        var price = NumberArgument(a, "preco_medio");
        var date = DateArgument(a, "data") ?? today.ToDateTime(TimeOnly.MinValue);
        if (ticker is null || quantity is null or <= 0 || price is null or <= 0)
            return Error("Faltam campos: ticker, quantidade (inteiro > 0) e preco_medio (> 0).");
        var t = TickerRules.Normalize(ticker);
        if (!TickerRules.IsB3(t) && !TickerRules.IsCurrency(t))
            return Error("Por enquanto só ativos da B3 (ex.: PETR4, MXRF11) ou moedas (USD). Renda fixa ainda é cadastrada pela API.");

        proposals.Add(new(ProposalActions.Create, ProposalEntities.Investment, null, null,
            new InvestmentData(t, (int)quantity.Value, price, date), TextArgument(a, "motivo"), Source: "chat"));
        return Ok();
    }

    private async Task<string> ProposeCorrectionAsync(JsonElement a, List<Proposal> proposals, DateOnly today, CancellationToken ct)
    {
        var (entity, id) = (TextArgument(a, "entidade"), (int?)NumberArgument(a, "id"));
        if (id is null) return Error("Informe o id. Use buscar_transacoes ou listar_investimentos para achá-lo.");
        var reason = TextArgument(a, "motivo");

        if (entity == ProposalEntities.Transaction)
        {
            var current = await db.Transactions.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
            if (current is null) return Error($"Transação {id} não existe.");
            var date = DateArgument(a, "data");
            if (date is not null && DateOnly.FromDateTime(date.Value) > today) return Error("A data não pode ser futura.");
            var data = new TransactionData(TextArgument(a, "descricao"), NumberArgument(a, "valor") is { } v ? Math.Abs(v) : null, date,
                TextArgument(a, "tipo") is { } tp ? ParseType(tp) : null, TextArgument(a, "categoria"));
            if (data is { Description: null, Amount: null, Date: null, Type: null, Category: null })
                return Error("Nenhum campo para corrigir.");
            proposals.Add(new(ProposalActions.Update, ProposalEntities.Transaction, id, data, null,
                JoinReason(reason, $"Hoje: {Describe(current)}"), Source: "chat"));
            return Ok();
        }
        if (entity == ProposalEntities.Investment)
        {
            var current = await db.Investments.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);
            if (current is null) return Error($"Investimento {id} não existe.");
            var quantity = NumberArgument(a, "quantidade");
            var data = new InvestmentData(TextArgument(a, "ticker"), quantity is { } q ? (int)q : null, NumberArgument(a, "preco_medio"), DateArgument(a, "data"));
            if (data is { Ticker: null, Quantity: null, AveragePrice: null, Date: null }) return Error("Nenhum campo para corrigir.");
            proposals.Add(new(ProposalActions.Update, ProposalEntities.Investment, id, null, data,
                JoinReason(reason, $"Hoje: {current.Ticker}, {current.Quantity} cotas a {Reais(current.AveragePrice)}"), Source: "chat"));
            return Ok();
        }
        return Error("entidade deve ser transacao ou investimento.");
    }

    private async Task<string> ProposeDeletionAsync(JsonElement a, List<Proposal> proposals, CancellationToken ct)
    {
        var (entity, id) = (TextArgument(a, "entidade"), (int?)NumberArgument(a, "id"));
        if (id is null) return Error("Informe o id.");
        var reason = TextArgument(a, "motivo");

        if (entity == ProposalEntities.Transaction)
        {
            var current = await db.Transactions.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
            if (current is null) return Error($"Transação {id} não existe.");
            // os dados atuais vão junto só para o cartão mostrar o que será excluído
            proposals.Add(new(ProposalActions.Delete, ProposalEntities.Transaction, id,
                new TransactionData(current.Description, current.Amount, current.Date, current.Type, current.Category), null, reason, Source: "chat"));
            return Ok();
        }
        if (entity == ProposalEntities.Investment)
        {
            var current = await db.Investments.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);
            if (current is null) return Error($"Investimento {id} não existe.");
            proposals.Add(new(ProposalActions.Delete, ProposalEntities.Investment, id, null,
                new InvestmentData(current.Ticker, current.Quantity, current.AveragePrice, current.Date), reason, Source: "chat"));
            return Ok();
        }
        return Error("entidade deve ser transacao ou investimento.");
    }

    // ---------- auxiliares ----------

    private static string Ok() =>
        """{"ok": true, "situacao": "Proposta registrada. Ela aparece num cartão e só é gravada quando a pessoa clicar em Confirmar."}""";
    private static string Error(string m) => JsonSerializer.Serialize(new { erro = m });

    private static string? TextArgument(JsonElement a, string name) =>
        a.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString())
            ? v.GetString()!.Trim() : null;

    private static decimal? NumberArgument(JsonElement a, string name) =>
        !a.TryGetProperty(name, out var v) ? null : v.ValueKind switch
        {
            JsonValueKind.Number when v.TryGetDecimal(out var d) => d,
            JsonValueKind.String => BrazilianTextParser.ParseAmount(v.GetString()),
            _ => null,
        };

    private static DateTime? DateArgument(JsonElement a, string name) => BrazilianTextParser.ParseDate(TextArgument(a, name));

    private static TransactionType? ParseType(string text) => TransactionFingerprint.Normalize(text) switch
    {
        "receita" or "entrada" or "income" or "1" => TransactionType.Income,
        "despesa" or "saida" or "gasto" or "expense" or "2" => TransactionType.Expense,
        _ => null,
    };

    private static string Reais(decimal v) => v.ToString("C", new CultureInfo("pt-BR"));
    private static string Describe(Transaction t) => $"{t.Description}, {Reais(t.Amount)}, {t.Date:dd/MM/yyyy}, {t.Category}";
    private static string? JoinReason(string? a, string b) => string.IsNullOrWhiteSpace(a) ? b : $"{a} ({b})";
}
