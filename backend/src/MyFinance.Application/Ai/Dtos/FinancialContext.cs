// =====================================================================
// CONTEXTO FINANCEIRO (o que o Angular envia para a IA)
//
// Espelha ia/contexto.ts do frontend. Cada aba manda só as partes que
// importam para ela; por isso quase tudo é opcional.
// É dado sensível: nunca registrar em log.
// =====================================================================

namespace MyFinance.Application.Ai.Dtos;

public record TotalCategoria(string Categoria, decimal Valor, decimal Percentual);

public record PeriodoAnterior(decimal Total, List<TotalCategoria> PorCategoria);

public record ResumoTransacoes(
    decimal Total,
    int Quantidade,
    List<TotalCategoria> PorCategoria,
    PeriodoAnterior? Anterior);

public record MesEmAndamento(int Dia, int DiasNoMes);

public record MetaNoContexto(string Nome, decimal Alvo, decimal Guardado, string Prazo, int MesesRestantes);

public record TotalClasse(string Classe, decimal Valor, decimal Percentual);

public record AtivoNoContexto(string Nome, string Classe, decimal Atual, decimal Rendimento);

public record CarteiraNoContexto(
    decimal Patrimonio,
    decimal Investido,
    decimal Rentabilidade,
    List<TotalClasse> Classes,
    List<AtivoNoContexto> Ativos);

/// <summary>null = indicador indisponível (a linha sai da folha de fatos). IPCA e IGP-M em 12 meses.</summary>
public record IndicadoresNoContexto(decimal? Dolar, decimal? Selic, decimal? Ipca, decimal? Igpm);

public record ContextoFinanceiro(
    string Periodo,
    MesEmAndamento? MesEmAndamento = null,
    ResumoTransacoes? Receitas = null,
    ResumoTransacoes? Despesas = null,
    decimal? SobraMediaMensal = null,
    decimal? DespesaMediaMensal = null,
    List<MetaNoContexto>? Metas = null,
    string? Perfil = null,
    CarteiraNoContexto? Carteira = null,
    IndicadoresNoContexto? Indicadores = null);
