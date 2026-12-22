using System.ComponentModel;
using MyFinance.Application.Proposals.Dtos;

namespace MyFinance.Application.Ai.Dtos;

public record Mensagem(
    [property: Description("'voce' ou 'ia'.")] string Autor,
    string Texto,
    DateTime? Em);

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
    [property: Description("Mudanças propostas pela IA; só são gravadas depois de confirmadas em /api/propostas/aplicar.")] List<Proposta> Propostas);
