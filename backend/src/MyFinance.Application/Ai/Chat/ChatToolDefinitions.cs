// =====================================================================
// CHAT TOOL DEFINITIONS (ferramentas que o modelo pode pedir)
//
// O QUE FAZ: descreve cada ferramenta no formato "tools" da OpenAI.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: ChatAgent
//
// Este JSON vai para o modelo: mudar um texto daqui muda o comportamento da IA.
// Quem executa os pedidos é o ChatToolExecutor.
// =====================================================================

using System.Text.Json.Nodes;

namespace MyFinance.Application.Ai.Chat;

public static class ChatToolDefinitions
{
    // ---------- definição das ferramentas (formato "tools" da OpenAI) ----------

    public static readonly JsonArray Tools = JsonNode.Parse("""
    [
      {"type":"function","function":{"name":"buscar_transacoes",
        "description":"Busca lançamentos no banco. Use antes de corrigir ou excluir, para achar o id. Todos os filtros são opcionais.",
        "parameters":{"type":"object","properties":{
          "de":{"type":"string","description":"Data inicial AAAA-MM-DD"},
          "ate":{"type":"string","description":"Data final AAAA-MM-DD"},
          "texto":{"type":"string","description":"Parte da descrição, ex.: ifood"},
          "categoria":{"type":"string"},
          "tipo":{"type":"string","enum":["receita","despesa"]},
          "valor":{"type":"number","description":"Valor exato em reais"}}}}},
      {"type":"function","function":{"name":"listar_investimentos",
        "description":"Lista os investimentos cadastrados, com id, ticker, quantidade e preço médio.",
        "parameters":{"type":"object","properties":{}}}},
      {"type":"function","function":{"name":"propor_lancamento",
        "description":"Propõe ADICIONAR uma receita ou despesa. Não grava: a pessoa confirma num cartão.",
        "parameters":{"type":"object","required":["descricao","valor","data","tipo","categoria"],"properties":{
          "descricao":{"type":"string"},
          "valor":{"type":"number","description":"Positivo, em reais"},
          "data":{"type":"string","description":"AAAA-MM-DD, nunca no futuro"},
          "tipo":{"type":"string","enum":["receita","despesa"]},
          "categoria":{"type":"string","description":"Prefira uma categoria que já existe"},
          "motivo":{"type":"string","description":"Frase curta explicando a proposta"}}}}},
      {"type":"function","function":{"name":"propor_investimento",
        "description":"Propõe ADICIONAR um ativo da B3 (ação, FII, ETF) ou moeda. Não grava: a pessoa confirma.",
        "parameters":{"type":"object","required":["ticker","quantidade","preco_medio"],"properties":{
          "ticker":{"type":"string"},
          "quantidade":{"type":"integer"},
          "preco_medio":{"type":"number","description":"Em reais"},
          "data":{"type":"string","description":"AAAA-MM-DD da compra"},
          "motivo":{"type":"string"}}}}},
      {"type":"function","function":{"name":"propor_correcao",
        "description":"Propõe CORRIGIR um lançamento ou investimento existente (precisa do id). Envie só os campos que mudam.",
        "parameters":{"type":"object","required":["entidade","id"],"properties":{
          "entidade":{"type":"string","enum":["transacao","investimento"]},
          "id":{"type":"integer"},
          "descricao":{"type":"string"},"valor":{"type":"number"},"data":{"type":"string"},
          "tipo":{"type":"string","enum":["receita","despesa"]},"categoria":{"type":"string"},
          "ticker":{"type":"string"},"quantidade":{"type":"integer"},"preco_medio":{"type":"number"},
          "motivo":{"type":"string"}}}}},
      {"type":"function","function":{"name":"propor_exclusao",
        "description":"Propõe EXCLUIR um lançamento ou investimento existente (precisa do id).",
        "parameters":{"type":"object","required":["entidade","id"],"properties":{
          "entidade":{"type":"string","enum":["transacao","investimento"]},
          "id":{"type":"integer"},
          "motivo":{"type":"string"}}}}}
    ]
    """)!.AsArray();
}
