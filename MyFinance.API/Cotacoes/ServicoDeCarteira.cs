// =====================================================================
// CARTEIRA CALCULADA
//
// Junta o que está no banco (quantidade, preço médio) com o preço atual.
//   Renda variável: atual = quantidade × preço em reais.
//   Renda fixa:     atual = valor aplicado (o cálculo pelo CDI/IPCA é outra etapa).
// Sem cotação nenhuma, o ativo aparece pelo valor aplicado e marcado como desatualizado.
// =====================================================================

using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using MyFinance.API.Data;
using MyFinance.API.Features;

namespace MyFinance.API.Cotacoes;

public record ItemDaCarteira(
    int Id,
    [property: Description("Nome exibido: o ticker ou o nome do título.")] string Nome,
    string? Ticker,
    [property: Description("Ações, Fundos imobiliários, ETFs, Internacional ou Renda fixa.")] string Classe,
    decimal Quantidade,
    decimal PrecoMedio,
    [property: Description("Quantidade × preço médio.")] decimal Investido,
    [property: Description("Preço atual em reais; nulo na renda fixa ou sem cotação.")] decimal? PrecoAtual,
    [property: Description("Valor de hoje em reais.")] decimal Atual,
    [property: Description("Rentabilidade em %, sobre o investido.")] decimal Rendimento,
    [property: Description("brapi, yahoo, valor aplicado ou sem cotação.")] string Fonte,
    DateTimeOffset? Horario,
    [property: Description("true quando o preço não é o atual.")] bool Desatualizada);

public class ServicoDeCarteira(AppDbContext db, ServicoDeCotacoes cotacoes, ClassificadorDeAtivos classificador)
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
