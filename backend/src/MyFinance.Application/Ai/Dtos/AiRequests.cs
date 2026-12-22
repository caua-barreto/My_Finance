// =====================================================================
// AI REQUESTS (corpo das rotas de IA)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: AiEndpoints
// =====================================================================

using System.ComponentModel;
using System.Text.Json.Serialization;
using MyFinance.Application.Proposals.Dtos;

namespace MyFinance.Application.Ai.Dtos;

public record ChatMessage(
    [property: JsonPropertyName("autor"), Description("'voce' ou 'ia'.")] string Author,
    [property: JsonPropertyName("texto")] string Text,
    [property: JsonPropertyName("em")] DateTime? At);

public record AnalysisRequest(
    [property: JsonPropertyName("secao"), Description("resumo, receitas, despesas, metas ou investimentos.")] string Section,
    [property: JsonPropertyName("contexto"), Description("Dados que a aba envia para a IA (montados em features/ai/data/financial-context.ts no frontend).")] FinancialContext Context);

public record ChatRequest(
    [property: JsonPropertyName("secao"), Description("resumo, receitas, despesas, metas ou investimentos.")] string Section,
    [property: JsonPropertyName("contexto"), Description("Os mesmos dados enviados para a análise da aba.")] FinancialContext Context,
    [property: JsonPropertyName("historico"), Description("Mensagens anteriores da conversa; só as últimas são enviadas ao modelo.")] List<ChatMessage>? History,
    [property: JsonPropertyName("pergunta"), Description("Pergunta do usuário, até 1000 caracteres.")] string Question);

public record ChatResponse(
    [property: JsonPropertyName("texto")] string Text,
    [property: JsonPropertyName("propostas"), Description("Mudanças propostas pela IA; só são gravadas depois de confirmadas em /api/propostas/aplicar.")] List<Proposal> Proposals);
