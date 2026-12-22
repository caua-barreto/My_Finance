// =====================================================================
// AGENTE DO CHAT: conversa que LÊ o banco e PROPÕE mudanças.
//
//   pergunta ─► modelo ─┬─► texto final ─────────────────────────► resposta
//                       └─► ferramentas ─► C# executa ─► modelo (até 4 rodadas)
//
// Ferramentas de LEITURA (buscar_transacoes, listar_investimentos) consultam o
// banco. Ferramentas de PROPOSTA só guardam uma Proposta: nada é gravado.
// A tela mostra cada proposta num cartão; só o clique em Confirmar chama
// POST /api/propostas/aplicar, que valida e grava.
// =====================================================================

using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MyFinance.API.Cotacoes;
using MyFinance.API.Data;
using MyFinance.API.Features;
using MyFinance.API.Ia.Fatos;
using MyFinance.API.Ia.Provedores;
using MyFinance.API.Propostas;

namespace MyFinance.API.Ia;

public record RespostaDoAgente(string Texto, List<Proposta> Propostas);

public class AgenteDoChat(
    AppDbContext db,
    IProvedorIA provedor,
    Especialistas.Especialistas prompts,
    IOptionsMonitor<SystemPromptOpcoes> textos,
    IOptionsMonitor<ConversaOpcoes> conversaOpcoes,
    TimeProvider relogio,
    ILogger<AgenteDoChat> log)
{
    public const int MaximoDeRodadas = 4;
    public const int MaximoDePropostas = 20;
    private const int MaximoDeResultados = 30;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Limite de caracteres da pergunta (configs.json → Conversa).</summary>
    public int TamanhoMaximoDaPergunta => conversaOpcoes.CurrentValue.TamanhoMaximoDaPergunta;

    public async Task<RespostaDoAgente> ConversarAsync(
        string secao, ContextoFinanceiro contexto, IEnumerable<Mensagem> historico, string pergunta, CancellationToken ct)
    {
        var hoje = DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);
        var mensagens = new List<MensagemIA>
        {
            new("system",
                $"{prompts.SistemaConversa(secao, hoje)}\n\n{SystemPromptOpcoes.Juntar(textos.CurrentValue.FerramentasDoChat)}\n\n" +
                $"HOJE: {hoje:yyyy-MM-dd} ({hoje.ToString("dddd", new CultureInfo("pt-BR"))})"),
            new("user", prompts.MensagemDeFatos(CalculadoraDeFatos.Montar(contexto))),
            new("assistant", prompts.AberturaDaConversa),
        };
        foreach (var m in historico.TakeLast(conversaOpcoes.CurrentValue.MensagensDeHistorico))
            if (!string.IsNullOrWhiteSpace(m.Texto))
                mensagens.Add(new(m.Autor == "ia" ? "assistant" : "user", m.Texto));
        mensagens.Add(new("user", pergunta.Trim()));

        var propostas = new List<Proposta>();
        var cronometro = Stopwatch.StartNew();
        for (var rodada = 1; ; rodada++)
        {
            // Última rodada sem ferramentas: o modelo é obrigado a responder em texto.
            if (rodada == MaximoDeRodadas)
            {
                var final = await provedor.CompletarAsync(SemFerramentas(mensagens), json: false, ct);
                return Terminar(final, propostas, secao, rodada, cronometro);
            }

            var resposta = await provedor.CompletarComFerramentasAsync(mensagens, Ferramentas, ct);
            if (resposta.Chamadas.Count == 0)
                return Terminar(resposta.Texto ?? "", propostas, secao, rodada, cronometro);

            mensagens.Add(new("assistant", resposta.Texto ?? "", resposta.Chamadas));
            foreach (var chamada in resposta.Chamadas)
                mensagens.Add(new("tool", await ExecutarAsync(chamada, propostas, hoje, ct), IdDaChamada: chamada.Id));
        }
    }

    private RespostaDoAgente Terminar(string texto, List<Proposta> propostas, string secao, int rodadas, Stopwatch cronometro)
    {
        log.LogInformation("Conversa em {Secao}: {Rodadas} rodada(s), {Propostas} proposta(s), {Ms} ms",
            secao, rodadas, propostas.Count, cronometro.ElapsedMilliseconds);
        var limpo = ValidadorDeAnalise.LimparTexto(texto);
        if (string.IsNullOrWhiteSpace(limpo))
            limpo = propostas.Count > 0 ? "Preparei as mudanças abaixo. Confira e confirme." : "Não consegui responder agora.";
        return new(limpo, propostas);
    }

    /// <summary>Histórico sem as trocas de ferramenta, resumidas em texto (para a rodada final).</summary>
    private static List<MensagemIA> SemFerramentas(List<MensagemIA> mensagens) =>
        mensagens.Select(m => m.Papel == "tool" ? new MensagemIA("user", $"[resultado da ferramenta] {m.Conteudo}")
                            : m.Chamadas is not null ? new MensagemIA("assistant", string.IsNullOrWhiteSpace(m.Conteudo) ? "(consultando os dados)" : m.Conteudo)
                            : m).ToList();

    // ---------------------------------------------------------------
    // Execução das ferramentas. Erros voltam ao modelo como {"erro": ...}
    // para ele corrigir ou perguntar à pessoa; nunca derrubam a conversa.
    // ---------------------------------------------------------------

    public async Task<string> ExecutarAsync(ChamadaDeFerramenta chamada, List<Proposta> propostas, DateOnly hoje, CancellationToken ct)
    {
        JsonElement a;
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(chamada.Argumentos) ? "{}" : chamada.Argumentos);
            a = doc.RootElement.Clone();
        }
        catch (JsonException) { return Erro("Argumentos em JSON inválido."); }
        if (a.ValueKind != JsonValueKind.Object) return Erro("Argumentos devem ser um objeto.");

        if (chamada.Nome.StartsWith("propor_") && propostas.Count >= MaximoDePropostas)
            return Erro($"Limite de {MaximoDePropostas} propostas por resposta atingido.");

        return chamada.Nome switch
        {
            "buscar_transacoes" => await BuscarTransacoesAsync(a, ct),
            "listar_investimentos" => await ListarInvestimentosAsync(ct),
            "propor_lancamento" => ProporLancamento(a, propostas, hoje),
            "propor_investimento" => ProporInvestimento(a, propostas, hoje),
            "propor_correcao" => await ProporCorrecaoAsync(a, propostas, hoje, ct),
            "propor_exclusao" => await ProporExclusaoAsync(a, propostas, ct),
            _ => Erro($"Ferramenta '{chamada.Nome}' não existe."),
        };
    }

    private async Task<string> BuscarTransacoesAsync(JsonElement a, CancellationToken ct)
    {
        var consulta = db.Transactions.AsNoTracking().AsQueryable();
        if (Data(a, "de") is { } de) consulta = consulta.Where(t => t.Date >= de);
        if (Data(a, "ate") is { } ate) { var fim = ate.AddDays(1); consulta = consulta.Where(t => t.Date < fim); }
        if (Texto(a, "tipo") is { } tipo && Tipo(tipo) is { } tp) consulta = consulta.Where(t => t.Type == tp);
        if (Numero(a, "valor") is { } valor) { var v = Math.Abs(valor); consulta = consulta.Where(t => t.Amount == v); }

        // filtros de texto em memória: o SQLite não compara sem acento
        var lista = await consulta.OrderByDescending(t => t.Date).Take(2000).ToListAsync(ct);
        if (Texto(a, "categoria") is { } cat)
        {
            var c = Impressao.Normalizar(cat);
            lista = lista.Where(t => Impressao.Normalizar(t.Category).Contains(c)).ToList();
        }
        if (Texto(a, "texto") is { } txt)
        {
            var c = Impressao.Normalizar(txt);
            lista = lista.Where(t => Impressao.Normalizar(t.Description).Contains(c)).ToList();
        }

        var encontrados = lista.Take(MaximoDeResultados).Select(t => new
        {
            id = t.Id, data = t.Date.ToString("yyyy-MM-dd"), descricao = t.Description, valor = t.Amount,
            tipo = t.Type == TransactionType.Income ? "receita" : "despesa", categoria = t.Category,
        });
        return JsonSerializer.Serialize(new { total = lista.Count, mostrando = Math.Min(lista.Count, MaximoDeResultados), transacoes = encontrados }, Json);
    }

    private async Task<string> ListarInvestimentosAsync(CancellationToken ct)
    {
        var lista = await db.Investments.AsNoTracking().OrderBy(i => i.Ticker).ToListAsync(ct);
        return JsonSerializer.Serialize(new
        {
            investimentos = lista.Select(i => new
            {
                id = i.Id, ticker = i.Ticker, quantidade = i.Quantity, precoMedio = i.AveragePrice,
                data = i.Date.ToString("yyyy-MM-dd"), tipo = i is Equity ? "renda variável" : "renda fixa",
            }),
        }, Json);
    }

    private static string ProporLancamento(JsonElement a, List<Proposta> propostas, DateOnly hoje)
    {
        var descricao = Texto(a, "descricao");
        var valor = Numero(a, "valor");
        var data = Data(a, "data");
        var tipo = Tipo(Texto(a, "tipo") ?? "despesa");
        var categoria = Texto(a, "categoria");
        if (descricao is null || valor is null or 0 || data is null || tipo is null || categoria is null)
            return Erro("Faltam campos: descricao, valor, data (AAAA-MM-DD), tipo (receita ou despesa) e categoria. Pergunte à pessoa o que faltar.");
        if (DateOnly.FromDateTime(data.Value) > hoje) return Erro("A data não pode ser futura.");

        propostas.Add(new(Acoes.Criar, Entidades.Transacao, null,
            new DadosDaTransacao(descricao, Math.Abs(valor.Value), data, tipo, categoria), null,
            Texto(a, "motivo"), Origem: "chat"));
        return Ok();
    }

    private static string ProporInvestimento(JsonElement a, List<Proposta> propostas, DateOnly hoje)
    {
        var ticker = Texto(a, "ticker");
        var quantidade = Numero(a, "quantidade");
        var preco = Numero(a, "preco_medio");
        var data = Data(a, "data") ?? hoje.ToDateTime(TimeOnly.MinValue);
        if (ticker is null || quantidade is null or <= 0 || preco is null or <= 0)
            return Erro("Faltam campos: ticker, quantidade (inteiro > 0) e preco_medio (> 0).");
        var t = Tickers.Normalizar(ticker);
        if (!Tickers.EhB3(t) && !Tickers.EhMoeda(t))
            return Erro("Por enquanto só ativos da B3 (ex.: PETR4, MXRF11) ou moedas (USD). Renda fixa ainda é cadastrada pela API.");

        propostas.Add(new(Acoes.Criar, Entidades.Investimento, null, null,
            new DadosDoInvestimento(t, (int)quantidade.Value, preco, data), Texto(a, "motivo"), Origem: "chat"));
        return Ok();
    }

    private async Task<string> ProporCorrecaoAsync(JsonElement a, List<Proposta> propostas, DateOnly hoje, CancellationToken ct)
    {
        var (entidade, id) = (Texto(a, "entidade"), (int?)Numero(a, "id"));
        if (id is null) return Erro("Informe o id. Use buscar_transacoes ou listar_investimentos para achá-lo.");
        var motivo = Texto(a, "motivo");

        if (entidade == Entidades.Transacao)
        {
            var atual = await db.Transactions.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
            if (atual is null) return Erro($"Transação {id} não existe.");
            var data = Data(a, "data");
            if (data is not null && DateOnly.FromDateTime(data.Value) > hoje) return Erro("A data não pode ser futura.");
            var dados = new DadosDaTransacao(Texto(a, "descricao"), Numero(a, "valor") is { } v ? Math.Abs(v) : null, data,
                Texto(a, "tipo") is { } tp ? Tipo(tp) : null, Texto(a, "categoria"));
            if (dados is { Descricao: null, Valor: null, Data: null, Tipo: null, Categoria: null })
                return Erro("Nenhum campo para corrigir.");
            propostas.Add(new(Acoes.Alterar, Entidades.Transacao, id, dados, null,
                Juntar(motivo, $"Hoje: {Resumo(atual)}"), Origem: "chat"));
            return Ok();
        }
        if (entidade == Entidades.Investimento)
        {
            var atual = await db.Investments.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);
            if (atual is null) return Erro($"Investimento {id} não existe.");
            var quantidade = Numero(a, "quantidade");
            var dados = new DadosDoInvestimento(Texto(a, "ticker"), quantidade is { } q ? (int)q : null, Numero(a, "preco_medio"), Data(a, "data"));
            if (dados is { Ticker: null, Quantidade: null, PrecoMedio: null, Data: null }) return Erro("Nenhum campo para corrigir.");
            propostas.Add(new(Acoes.Alterar, Entidades.Investimento, id, null, dados,
                Juntar(motivo, $"Hoje: {atual.Ticker}, {atual.Quantity} cotas a {Reais(atual.AveragePrice)}"), Origem: "chat"));
            return Ok();
        }
        return Erro("entidade deve ser transacao ou investimento.");
    }

    private async Task<string> ProporExclusaoAsync(JsonElement a, List<Proposta> propostas, CancellationToken ct)
    {
        var (entidade, id) = (Texto(a, "entidade"), (int?)Numero(a, "id"));
        if (id is null) return Erro("Informe o id.");
        var motivo = Texto(a, "motivo");

        if (entidade == Entidades.Transacao)
        {
            var atual = await db.Transactions.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
            if (atual is null) return Erro($"Transação {id} não existe.");
            // os dados atuais vão junto só para o cartão mostrar o que será excluído
            propostas.Add(new(Acoes.Excluir, Entidades.Transacao, id,
                new DadosDaTransacao(atual.Description, atual.Amount, atual.Date, atual.Type, atual.Category), null, motivo, Origem: "chat"));
            return Ok();
        }
        if (entidade == Entidades.Investimento)
        {
            var atual = await db.Investments.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);
            if (atual is null) return Erro($"Investimento {id} não existe.");
            propostas.Add(new(Acoes.Excluir, Entidades.Investimento, id, null,
                new DadosDoInvestimento(atual.Ticker, atual.Quantity, atual.AveragePrice, atual.Date), motivo, Origem: "chat"));
            return Ok();
        }
        return Erro("entidade deve ser transacao ou investimento.");
    }

    // ---------- auxiliares ----------

    private static string Ok() =>
        """{"ok": true, "situacao": "Proposta registrada. Ela aparece num cartão e só é gravada quando a pessoa clicar em Confirmar."}""";
    private static string Erro(string m) => JsonSerializer.Serialize(new { erro = m });

    private static string? Texto(JsonElement a, string nome) =>
        a.TryGetProperty(nome, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString())
            ? v.GetString()!.Trim() : null;

    private static decimal? Numero(JsonElement a, string nome) =>
        !a.TryGetProperty(nome, out var v) ? null : v.ValueKind switch
        {
            JsonValueKind.Number when v.TryGetDecimal(out var d) => d,
            JsonValueKind.String => MyFinance.API.Importacao.Conversao.Valor(v.GetString()),
            _ => null,
        };

    private static DateTime? Data(JsonElement a, string nome) => MyFinance.API.Importacao.Conversao.Data(Texto(a, nome));

    private static TransactionType? Tipo(string texto) => Impressao.Normalizar(texto) switch
    {
        "receita" or "entrada" or "income" or "1" => TransactionType.Income,
        "despesa" or "saida" or "gasto" or "expense" or "2" => TransactionType.Expense,
        _ => null,
    };

    private static string Reais(decimal v) => v.ToString("C", new CultureInfo("pt-BR"));
    private static string Resumo(Transaction t) => $"{t.Description}, {Reais(t.Amount)}, {t.Date:dd/MM/yyyy}, {t.Category}";
    private static string? Juntar(string? a, string b) => string.IsNullOrWhiteSpace(a) ? b : $"{a} ({b})";

    // ---------- definição das ferramentas (formato "tools" da OpenAI) ----------

    public static readonly JsonArray Ferramentas = JsonNode.Parse("""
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
