// =====================================================================
// PROPOSTAS
//
// Tudo que a IA ou a importação quer mudar no banco vira uma Proposta.
// Nada é gravado até o usuário confirmar na tela: a tela manda as propostas
// aceitas para POST /api/propostas/aplicar, que valida e grava tudo de uma vez.
// =====================================================================

using System.ComponentModel;
using MyFinance.Application.Investments.Dtos;
using MyFinance.Application.Transactions.Dtos;
using MyFinance.Domain.Transactions;

namespace MyFinance.Application.Proposals.Dtos;

public static class Acoes
{
    public const string Criar = "criar";
    public const string Alterar = "alterar";
    public const string Excluir = "excluir";
}

public static class Entidades
{
    public const string Transacao = "transacao";
    public const string Investimento = "investimento";
}

public record DadosDaTransacao(
    string? Descricao,
    [property: Description("Valor positivo, em reais.")] decimal? Valor,
    DateTime? Data,
    [property: Description("1 = receita, 2 = despesa.")] TransactionType? Tipo,
    string? Categoria);

public record DadosDoInvestimento(
    string? Ticker,
    int? Quantidade,
    [property: Description("Preço médio, em reais.")] decimal? PrecoMedio,
    DateTime? Data);

public record Proposta(
    [property: Description("criar, alterar ou excluir.")] string Acao,
    [property: Description("transacao ou investimento.")] string Entidade,
    [property: Description("Id do registro, para alterar ou excluir.")] int? Id,
    DadosDaTransacao? Transacao,
    DadosDoInvestimento? Investimento,
    [property: Description("Por que a IA ou a importação propôs isso.")] string? Motivo,
    [property: Description("true quando já existe um lançamento igual no banco.")] bool Duplicada = false,
    [property: Description("chat ou importacao.")] string? Origem = null);

public record PedidoAplicar([property: Description("As propostas aceitas pelo usuário (até 200).")] List<Proposta> Propostas);

public record ErroDeProposta(int Indice, string Mensagem);

public record ResultadoAplicar(
    [property: Description("Transações criadas ou alteradas.")] List<TransactionResponse> Transacoes,
    [property: Description("Ids de transações excluídas.")] List<int> TransacoesExcluidas,
    [property: Description("Investimentos criados ou alterados.")] List<InvestmentResponse> Investimentos,
    [property: Description("Ids de investimentos excluídos.")] List<int> InvestimentosExcluidos);
