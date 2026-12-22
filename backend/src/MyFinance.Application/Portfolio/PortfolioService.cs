// =====================================================================
// CARTEIRA CALCULADA
//
// Junta o que está no banco (quantidade, preço médio) com o preço atual.
//   Renda variável: atual = quantidade × preço em reais.
//   Renda fixa:     atual = valor aplicado (o cálculo pelo CDI/IPCA é outra etapa).
// Sem cotação nenhuma, o ativo aparece pelo valor aplicado e marcado como desatualizado.
// =====================================================================

using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Abstractions;
using MyFinance.Application.Portfolio.Dtos;
using MyFinance.Application.Quotes;
using MyFinance.Domain.Investments;

namespace MyFinance.Application.Portfolio;

public class ServicoDeCarteira(IAppDbContext db, ServicoDeCotacoes cotacoes, IClassificadorDeAtivos classificador)
{
    public async Task<List<ItemDaCarteira>> MontarAsync(CancellationToken ct)
    {
        var investimentos = await db.Investments.AsNoTracking().ToListAsync(ct);
        var itens = await Task.WhenAll(investimentos.Select(i => i switch
        {
            Equity e => RendaVariavelAsync(e, ct),
            _ => Task.FromResult(RendaFixa(i)),
        }));
        return itens.OrderByDescending(i => i.Atual).ToList();
    }

    private async Task<ItemDaCarteira> RendaVariavelAsync(Equity e, CancellationToken ct)
    {
        var ticker = Tickers.Normalizar(e.Ticker ?? "");
        var investido = e.Quantity * e.AveragePrice;
        var cotacao = cotacoes.BuscarAsync(ticker, ct);
        var classe = classificador.ClasseAsync(ticker, ct);
        await Task.WhenAll(cotacao, classe);
        var c = await cotacao;

        if (c?.PrecoEmReais is not { } preco)
            return new(e.Id, ticker, ticker, await classe, e.Quantity, e.AveragePrice, investido,
                null, investido, 0, "sem cotação", c?.Horario, true);

        var atual = Math.Round(e.Quantity * preco, 2);
        return new(e.Id, ticker, ticker, await classe, e.Quantity, e.AveragePrice, investido,
            preco, atual, Rendimento(investido, atual), c.Fonte, c.Horario, c.Desatualizada);
    }

    private static ItemDaCarteira RendaFixa(Investment i)
    {
        var investido = i.Quantity * i.AveragePrice;
        return new(i.Id, i.Ticker ?? "Renda fixa", null, Classes.RendaFixa, i.Quantity, i.AveragePrice,
            investido, null, investido, 0, "valor aplicado", null, false);
    }

    private static decimal Rendimento(decimal investido, decimal atual) =>
        investido == 0 ? 0 : Math.Round((atual - investido) / investido * 100, 2);
}
