// =====================================================================
// PROPOSAL (proposta de mudança)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: ChatToolExecutor, StatementImportService, ProposalApplier
//
// Tudo que a IA ou a importação quer mudar no banco vira uma Proposal.
// Nada é gravado até a pessoa confirmar na tela:
//
//   chat ou extrato ─► Proposal ─► cartão na tela ─► Confirmar
//                                      ─► POST /api/propostas/aplicar ─► banco
//
// LEGENDA (os valores vão no JSON, por isso ficam em português):
//   ProposalActions  = criar, alterar, excluir
//   ProposalEntities = transacao, investimento
// =====================================================================

using System.ComponentModel;
using System.Text.Json.Serialization;
using MyFinance.Application.Investments.Dtos;
using MyFinance.Application.Transactions.Dtos;
using MyFinance.Domain.Transactions;

namespace MyFinance.Application.Proposals.Dtos;

public static class ProposalActions
{
    public const string Create = "criar";
    public const string Update = "alterar";
    public const string Delete = "excluir";
}

public static class ProposalEntities
{
    public const string Transaction = "transacao";
    public const string Investment = "investimento";
}

public record TransactionData(
    [property: JsonPropertyName("descricao")] string? Description,
    [property: JsonPropertyName("valor"), Description("Valor positivo, em reais.")] decimal? Amount,
    [property: JsonPropertyName("data")] DateTime? Date,
    [property: JsonPropertyName("tipo"), Description("1 = receita, 2 = despesa.")] TransactionType? Type,
    [property: JsonPropertyName("categoria")] string? Category);

public record InvestmentData(
    string? Ticker,
    [property: JsonPropertyName("quantidade")] int? Quantity,
    [property: JsonPropertyName("precoMedio"), Description("Preço médio, em reais.")] decimal? AveragePrice,
    [property: JsonPropertyName("data")] DateTime? Date);

public record Proposal(
    [property: JsonPropertyName("acao"), Description("criar, alterar ou excluir.")] string Action,
    [property: JsonPropertyName("entidade"), Description("transacao ou investimento.")] string Entity,
    [property: Description("Id do registro, para alterar ou excluir.")] int? Id,
    [property: JsonPropertyName("transacao")] TransactionData? Transaction,
    [property: JsonPropertyName("investimento")] InvestmentData? Investment,
    [property: JsonPropertyName("motivo"), Description("Por que a IA ou a importação propôs isso.")] string? Reason,
    [property: JsonPropertyName("duplicada"), Description("true quando já existe um lançamento igual no banco.")] bool IsDuplicate = false,
    [property: JsonPropertyName("origem"), Description("chat ou importacao.")] string? Source = null);

public record ApplyProposalsRequest(
    [property: JsonPropertyName("propostas"), Description("As propostas aceitas pelo usuário (até 200).")] List<Proposal> Proposals);

public record ProposalError(
    [property: JsonPropertyName("indice")] int Index,
    [property: JsonPropertyName("mensagem")] string Message);

public record ApplyProposalsResult(
    [property: JsonPropertyName("transacoes"), Description("Transações criadas ou alteradas.")] List<TransactionResponse> Transactions,
    [property: JsonPropertyName("transacoesExcluidas"), Description("Ids de transações excluídas.")] List<int> DeletedTransactions,
    [property: JsonPropertyName("investimentos"), Description("Investimentos criados ou alterados.")] List<InvestmentResponse> Investments,
    [property: JsonPropertyName("investimentosExcluidos"), Description("Ids de investimentos excluídos.")] List<int> DeletedInvestments);
