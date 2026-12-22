// =====================================================================
// COTAÇÃO: o preço de um ativo, de onde veio e se ainda vale.
// =====================================================================

using System.ComponentModel;

namespace MyFinance.Application.Quotes;

public record Cotacao(
    [property: Description("Ticker como o usuário cadastrou (PETR4, AAPL, USD).")] string Ticker,
    [property: Description("Nome do ativo, quando a fonte informa.")] string? Nome,
    [property: Description("Preço na moeda original.")] decimal Preco,
    [property: Description("Moeda do preço (BRL, USD).")] string Moeda,
    [property: Description("Preço convertido para reais. Nulo se não deu para converter.")] decimal? PrecoEmReais,
    [property: Description("Variação no dia, em %.")] decimal? VariacaoDiaPercentual,
    [property: Description("Horário do último negócio, segundo a fonte.")] DateTimeOffset? Horario,
    [property: Description("De onde veio o preço: brapi ou yahoo.")] string Fonte,
    [property: Description("true quando todas as fontes falharam e este é o último preço guardado.")] bool Desatualizada = false);
