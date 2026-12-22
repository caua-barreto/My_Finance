// =====================================================================
// ROTAS DE IA
//
//   POST /api/ia/analise   { secao, contexto }                       → Analise
//   POST /api/ia/conversa  { secao, contexto, historico, pergunta }  → { texto }
//
// Erros devolvem { mensagem } com texto pronto para mostrar na tela:
//   400 pedido inválido · 503 IA sem chave · 502 falha do provedor
// =====================================================================

using MyFinance.API.Ia;
using MyFinance.API.Ia.Especialistas;
using MyFinance.API.Ia.Provedores;

namespace MyFinance.API.Endpoints;

public static class IaEndpoints
{
    private static IResult Erro(int status, string mensagem) => Results.Json(new ErroDaApi(mensagem), statusCode: status);

    private static IResult? Conferir(AnalistaIA analista, string? secao, ContextoFinanceiro? contexto)
    {
        if (secao is null || !Especialistas.Secoes.Contains(secao)) return Erro(400, "Seção desconhecida.");
        if (contexto is null) return Erro(400, "Faltou o contexto financeiro.");
        if (!analista.Configurado)
            return Erro(503, "A IA não está configurada no servidor. Defina a chave DeepSeek:ApiKey.");
        return null;
    }

    public static void MapIaEndpoints(this WebApplication app)
    {
        var ia = app.MapGroup("/api/ia");

        ia.MapPost("/analise", async (PedidoAnalise pedido, AnalistaIA analista, CancellationToken ct) =>
        {
            if (Conferir(analista, pedido.Secao, pedido.Contexto) is { } erro) return erro;
            try
            {
                return Results.Ok(await analista.AnalisarAsync(pedido.Secao, pedido.Contexto, ct));
            }
            catch (FalhaDoProvedorException e) { return Erro(502, e.Message); }
            catch (FormatoInvalidoException) { return Erro(502, "A IA respondeu num formato inesperado. Tente de novo."); }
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
        .Produces<Analise>(StatusCodes.Status200OK)
        .Produces<ErroDaApi>(StatusCodes.Status400BadRequest)
        .Produces<ErroDaApi>(StatusCodes.Status502BadGateway)
        .Produces<ErroDaApi>(StatusCodes.Status503ServiceUnavailable);

        ia.MapPost("/conversa", async (PedidoConversa pedido, AnalistaIA analista, AgenteDoChat agente, CancellationToken ct) =>
        {
            if (Conferir(analista, pedido.Secao, pedido.Contexto) is { } erro) return erro;
            if (string.IsNullOrWhiteSpace(pedido.Pergunta)) return Erro(400, "Escreva uma pergunta.");
            if (pedido.Pergunta.Length > agente.TamanhoMaximoDaPergunta)
                return Erro(400, $"A pergunta pode ter até {agente.TamanhoMaximoDaPergunta} caracteres.");
            try
            {
                var resposta = await agente.ConversarAsync(pedido.Secao, pedido.Contexto, pedido.Historico ?? [], pedido.Pergunta, ct);
                return Results.Ok(new RespostaConversa(resposta.Texto, resposta.Propostas));
            }
            catch (FalhaDoProvedorException e) { return Erro(502, e.Message); }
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
        .Produces<RespostaConversa>(StatusCodes.Status200OK)
        .Produces<ErroDaApi>(StatusCodes.Status400BadRequest)
        .Produces<ErroDaApi>(StatusCodes.Status502BadGateway)
        .Produces<ErroDaApi>(StatusCodes.Status503ServiceUnavailable);
    }
}

/// <summary>Corpo dos erros das rotas de IA: uma mensagem pronta para mostrar na tela.</summary>
public record ErroDaApi(string Mensagem);
