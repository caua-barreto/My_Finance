// =====================================================================
// APLICADOR DE PROPOSTAS
//
// 1. Valida TODAS as propostas (valor, data, categoria, id existente...).
// 2. Se alguma falhar, não grava nada e devolve os erros por item.
// 3. Se todas passarem, grava tudo numa única transação do banco.
// É o único caminho pelo qual chat e importação mudam dados.
// =====================================================================

using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Abstractions;
using MyFinance.Application.Investments.Dtos;
using MyFinance.Application.Proposals.Dtos;
using MyFinance.Application.Transactions.Dtos;
using MyFinance.Domain.Investments;
using MyFinance.Domain.Transactions;

namespace MyFinance.Application.Proposals;

public class AplicadorDePropostas(IAppDbContext db, TimeProvider relogio)
{
    public const int MaximoPorLote = 200;

    /// <summary>Erros por item; lista vazia quando dá para aplicar tudo.</summary>
    public async Task<List<ErroDeProposta>> ValidarAsync(IReadOnlyList<Proposta> propostas, CancellationToken ct)
    {
        var erros = new List<ErroDeProposta>();
        if (propostas.Count == 0) erros.Add(new(-1, "Nenhuma proposta enviada."));
        if (propostas.Count > MaximoPorLote) erros.Add(new(-1, $"No máximo {MaximoPorLote} propostas por vez."));
        if (erros.Count > 0) return erros;

        var amanha = relogio.GetLocalNow().Date.AddDays(1);
        for (var i = 0; i < propostas.Count; i++)
        {
            var p = propostas[i];
            string? erro = (p.Entidade, p.Acao) switch
            {
                (Entidades.Transacao, Acoes.Criar) => ValidarTransacao(p.Transacao, completa: true, amanha),
                (Entidades.Transacao, Acoes.Alterar) => await ExisteTransacao(p.Id, ct) ?? ValidarTransacao(p.Transacao, completa: false, amanha),
                (Entidades.Transacao, Acoes.Excluir) => await ExisteTransacao(p.Id, ct),
                (Entidades.Investimento, Acoes.Criar) => ValidarInvestimento(p.Investimento, completa: true),
                (Entidades.Investimento, Acoes.Alterar) => await ExisteInvestimento(p.Id, ct) ?? ValidarInvestimento(p.Investimento, completa: false),
                (Entidades.Investimento, Acoes.Excluir) => await ExisteInvestimento(p.Id, ct),
                _ => $"Ação '{p.Acao}' em '{p.Entidade}' não é aceita.",
            };
            if (erro is not null) erros.Add(new(i, erro));
        }
        return erros;
    }

    /// <summary>Grava tudo de uma vez. Chame só depois de ValidarAsync sem erros.</summary>
    public async Task<ResultadoAplicar> AplicarAsync(IReadOnlyList<Proposta> propostas, CancellationToken ct)
    {
        // As entidades só viram DTO depois do SaveChanges, quando o banco já gerou os ids.
        List<Transaction> transacoesGravadas = [];
        List<int> transacoesExcluidas = [];
        List<Investment> investimentosGravados = [];
        List<int> investimentosExcluidos = [];
        await using var transacao = await db.Database.BeginTransactionAsync(ct);

        foreach (var p in propostas)
        {
            var origem = p.Origem is "chat" or "importacao" ? p.Origem : "chat";
            switch (p.Entidade, p.Acao)
            {
                case (Entidades.Transacao, Acoes.Criar):
                {
                    var d = p.Transacao!;
                    var t = new Transaction
                    {
                        Description = d.Descricao?.Trim(),
                        Amount = Math.Abs(d.Valor!.Value),
                        Date = d.Data!.Value,
                        Type = d.Tipo!.Value,
                        Category = d.Categoria!.Trim(),
                        Origem = origem,
                    };
                    t.Impressao = Impressao.Calcular(t.Date, t.Amount, t.Description);
                    db.Transactions.Add(t);
                    transacoesGravadas.Add(t);
                    break;
                }
                case (Entidades.Transacao, Acoes.Alterar):
                {
                    var t = (await db.Transactions.FindAsync([p.Id!.Value], ct))!;
                    var d = p.Transacao!;
                    if (d.Descricao is not null) t.Description = d.Descricao.Trim();
                    if (d.Valor is { } v) t.Amount = Math.Abs(v);
                    if (d.Data is { } dt) t.Date = dt;
                    if (d.Tipo is { } tp) t.Type = tp;
                    if (!string.IsNullOrWhiteSpace(d.Categoria)) t.Category = d.Categoria.Trim();
                    t.Impressao = Impressao.Calcular(t.Date, t.Amount, t.Description);
                    transacoesGravadas.Add(t);
                    break;
                }
                case (Entidades.Transacao, Acoes.Excluir):
                    db.Transactions.Remove((await db.Transactions.FindAsync([p.Id!.Value], ct))!);
                    transacoesExcluidas.Add(p.Id.Value);
                    break;
                case (Entidades.Investimento, Acoes.Criar):
                {
                    var d = p.Investimento!;
                    var e = new Equity
                    {
                        Ticker = Tickers.Normalizar(d.Ticker!),
                        Quantity = d.Quantidade!.Value,
                        AveragePrice = d.PrecoMedio!.Value,
                        Date = d.Data ?? relogio.GetLocalNow().DateTime,
                        Type = InvestmentType.Equity,
                    };
                    db.Equities.Add(e);
                    investimentosGravados.Add(e);
                    break;
                }
                case (Entidades.Investimento, Acoes.Alterar):
                {
                    var i = (await db.Investments.FindAsync([p.Id!.Value], ct))!;
                    var d = p.Investimento!;
                    if (d.Quantidade is { } q) i.Quantity = q;
                    if (d.PrecoMedio is { } pm) i.AveragePrice = pm;
                    if (d.Data is { } dt) i.Date = dt;
                    if (!string.IsNullOrWhiteSpace(d.Ticker)) i.Ticker = Tickers.Normalizar(d.Ticker);
                    investimentosGravados.Add(i);
                    break;
                }
                case (Entidades.Investimento, Acoes.Excluir):
                    db.Investments.Remove((await db.Investments.FindAsync([p.Id!.Value], ct))!);
                    investimentosExcluidos.Add(p.Id.Value);
                    break;
            }
        }

        await db.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);
        return new(
            transacoesGravadas.Select(TransactionResponse.From).ToList(), transacoesExcluidas,
            investimentosGravados.Select(InvestmentResponse.From).ToList(), investimentosExcluidos);
    }

    private static string? ValidarTransacao(DadosDaTransacao? d, bool completa, DateTime amanha)
    {
        if (d is null) return "Faltaram os dados da transação.";
        if (completa && (d.Valor is null || d.Data is null || d.Tipo is null || string.IsNullOrWhiteSpace(d.Categoria)))
            return "Para criar, informe valor, data, tipo (receita ou despesa) e categoria.";
        if (d.Valor is { } v && v == 0) return "O valor não pode ser zero.";
        if (d.Data is { } dt && dt >= amanha) return "A data não pode ser no futuro.";
        if (d.Data is { } antiga && antiga.Year < 1990) return "A data parece errada.";
        if (d.Tipo is { } t && !Enum.IsDefined(t)) return "Tipo deve ser 1 (receita) ou 2 (despesa).";
        if (d.Descricao?.Length > 200) return "A descrição passa de 200 caracteres.";
        return null;
    }

    private static string? ValidarInvestimento(DadosDoInvestimento? d, bool completa)
    {
        if (d is null) return "Faltaram os dados do investimento.";
        if (completa && (string.IsNullOrWhiteSpace(d.Ticker) || d.Quantidade is null || d.PrecoMedio is null))
            return "Para criar, informe ticker, quantidade e preço médio.";
        if (completa && !Tickers.EhB3(Tickers.Normalizar(d.Ticker!)) && !Tickers.EhMoeda(Tickers.Normalizar(d.Ticker!)))
            return "Pelo chat só dá para criar ações, FIIs, ETFs e BDRs da B3 ou moedas.";
        if (d.Quantidade is <= 0) return "A quantidade precisa ser maior que zero.";
        if (d.PrecoMedio is <= 0) return "O preço médio precisa ser maior que zero.";
        return null;
    }

    private async Task<string?> ExisteTransacao(int? id, CancellationToken ct) =>
        id is { } i && await db.Transactions.AnyAsync(t => t.Id == i, ct) ? null : $"Transação {id} não existe.";

    private async Task<string?> ExisteInvestimento(int? id, CancellationToken ct) =>
        id is { } i && await db.Investments.AnyAsync(t => t.Id == i, ct) ? null : $"Investimento {id} não existe.";
}
