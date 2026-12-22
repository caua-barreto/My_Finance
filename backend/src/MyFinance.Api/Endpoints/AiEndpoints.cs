// =====================================================================
// AI ENDPOINTS (rotas de IA)
//
// CAMADA:    Api (entrada HTTP: recebe, chama o serviço e responde).
//
//   POST /api/ia/analise   { secao, contexto }                       → FinancialAnalysis
//   POST /api/ia/conversa  { secao, contexto, historico, pergunta }  → { texto }
//
// Erros devolvem { mensagem } com texto pronto para mostrar na tela:
//   400 pedido inválido · 503 IA sem chave · 502 falha do provedor
// =====================================================================

using MyFinance.Api.Contracts;
using MyFinance.Application.Ai;
using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Chat;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Prompts;

namespace MyFinance.Api.Endpoints;

public static class AiEndpoints
{
    private static IResult Error(int status, string message) => Results.Json(new ErrorResponse(message), statusCode: status);

    private static IResult? Check(FinancialAnalyst analyst, string? section, FinancialContext? context)
    {
        if (section is null || !SpecialistPrompts.Sections.Contains(section)) return Error(400, "Seção desconhecida.");
        if (context is null) return Error(400, "Faltou o contexto financeiro.");
        if (!analyst.IsConfigured)
            return Error(503, "A IA não está configurada no servidor. Defina a chave DeepSeek:ApiKey.");
        return null;
    }

    public static void MapAiEndpoints(this WebApplication app)
    {
        var ia = app.MapGroup("/api/ia");

        ia.MapPost("/analise", async (AnalysisRequest request, FinancialAnalyst analyst, CancellationToken ct) =>
        {
            if (Check(analyst, request.Section, request.Context) is { } error) return error;
            try
            {
                return Results.Ok(await analyst.AnalyzeAsync(request.Section, request.Context, ct));
            }
            catch (AiProviderException e) { return Error(502, e.Message); }
            catch (InvalidAnalysisFormatException) { return Error(502, "A IA respondeu num formato inesperado. Tente de novo."); }
        })
        .WithTags("IA")
        .WithSummary("Gerar análise de uma aba")
        .WithDescription("""
Gera o texto de análise de uma aba a partir do `contexto` que o frontend monta.

**Seções:** `resumo`, `receitas`, `despesas`, `metas`, `investimentos`.

**Como funciona:**
1. o C# calcula todos os números e monta uma *folha de fatos*;
2. o modelo (DeepSeek) só escreve o texto, copiando esses números;
3. a resposta é validada (parágrafos, até 4 insights, até 3 metas sugeridas).

**Resumo:** antes da chamada final, as análises de receitas, despesas, metas e investimentos são geradas em paralelo (ou lidas do cache) e entregues ao Resumo.

**Custo:** análises iguais (mesma seção e mesmos dados no mesmo dia) vêm do cache por 1 hora, sem chamar o modelo. Pedidos iguais ao mesmo tempo compartilham uma única chamada.

Parâmetros do modelo e textos dos prompts: `configs.json` e `system_prompt.json`, na raiz do repositório.
""")
        .Produces<FinancialAnalysis>(StatusCodes.Status200OK)
        .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
        .Produces<ErrorResponse>(StatusCodes.Status502BadGateway)
        .Produces<ErrorResponse>(StatusCodes.Status503ServiceUnavailable);

        ia.MapPost("/conversa", async (ChatRequest request, FinancialAnalyst analyst, ChatAgent agent, CancellationToken ct) =>
        {
            if (Check(analyst, request.Section, request.Context) is { } error) return error;
            if (string.IsNullOrWhiteSpace(request.Question)) return Error(400, "Escreva uma pergunta.");
            if (request.Question.Length > agent.MaxQuestionLength)
                return Error(400, $"A pergunta pode ter até {agent.MaxQuestionLength} caracteres.");
            try
            {
                var response = await agent.ReplyAsync(request.Section, request.Context, request.History ?? [], request.Question, ct);
                return Results.Ok(new ChatResponse(response.Text, response.Proposals));
            }
            catch (AiProviderException e) { return Error(502, e.Message); }
        })
        .WithTags("IA")
        .WithSummary("Conversar sobre uma aba")
        .WithDescription("""
Responde a uma pergunta sobre a aba, em texto, usando a mesma folha de fatos da análise.

- `historico`: mensagens anteriores (`autor`: `voce` ou `ia`); só as últimas 12 são enviadas ao modelo
- `pergunta`: até 1000 caracteres

Não passa pelo cache: cada pergunta é uma chamada ao modelo.

**O chat também propõe mudanças.** Pedidos como "gastei 45 no ifood ontem" ou "corrige a quantidade do PETR4 para 400"
fazem a IA consultar o banco (só leitura) e devolver `propostas`. Nada é gravado aqui: a tela mostra um cartão
e, ao confirmar, envia as propostas para `POST /api/propostas/aplicar`. No máximo 4 rodadas de ferramentas por pergunta.
""")
        .Produces<ChatResponse>(StatusCodes.Status200OK)
        .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
        .Produces<ErrorResponse>(StatusCodes.Status502BadGateway)
        .Produces<ErrorResponse>(StatusCodes.Status503ServiceUnavailable);
    }
}
