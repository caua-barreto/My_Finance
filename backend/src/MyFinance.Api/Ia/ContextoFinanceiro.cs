// =====================================================================
// CONTEXTO FINANCEIRO (o que o Angular envia para a IA)
//
// Espelha ia/contexto.ts do frontend. Cada aba manda só as partes que
// importam para ela; por isso quase tudo é opcional.
// É dado sensível: nunca registrar em log.
// =====================================================================

using System.ComponentModel;

namespace MyFinance.API.Ia;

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

// ---------- O que a IA devolve (mesmo formato de ia/ia.model.ts) ----------

public record Insight(string Tom, string Titulo, string Texto);

public record MetaSugerida(string Nome, decimal Alvo, string Prazo, string Motivo);

/// <summary>
/// ParaOResumo: destaques curtos que um especialista de área entrega ao
/// especialista do Resumo (fan-in). O frontend ignora esse campo.
/// </summary>
public record Analise(
    List<string> Topicos,
    DateTime GeradaEm,
    List<Insight> Insights,
    List<MetaSugerida> SugestoesDeMetas,
    List<string>? ParaOResumo = null);

public record Mensagem(
    [property: Description("'voce' ou 'ia'.")] string Autor,
    string Texto,
    DateTime? Em);

// ---------- Corpo das rotas ----------

public record PedidoAnalise(
    [property: Description("resumo, receitas, despesas, metas ou investimentos.")] string Secao,
    [property: Description("Dados que a aba envia para a IA (montados em ia/contexto.ts no frontend).")] ContextoFinanceiro Contexto);

public record PedidoConversa(
    [property: Description("resumo, receitas, despesas, metas ou investimentos.")] string Secao,
    [property: Description("Os mesmos dados enviados para a análise da aba.")] ContextoFinanceiro Contexto,
    [property: Description("Mensagens anteriores da conversa; só as últimas são enviadas ao modelo.")] List<Mensagem>? Historico,
    [property: Description("Pergunta do usuário, até 1000 caracteres.")] string Pergunta);

public record RespostaConversa(
    string Texto,
    [property: Description("Mudanças propostas pela IA; só são gravadas depois de confirmadas em /api/propostas/aplicar.")] List<MyFinance.API.Propostas.Proposta> Propostas);
