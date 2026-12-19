// =====================================================================
// ANALISTA IA (orquestrador)
//
// Fluxo: contexto → folha de fatos (C#) → prompt do especialista →
// provedor (DeepSeek) → validação → cache.
// O modelo nunca faz contas e nunca grava nada: só escreve texto.
//
// Pedidos iguais ao mesmo tempo esperam a MESMA geração (ChamadasEmAndamento),
// então o modelo é chamado uma vez só.
//
// Resumo (fan-in): antes da chamada final, as 4 áreas (receitas, despesas,
// metas, investimentos) são analisadas em paralelo, reaproveitando o cache,
// e os destaques delas entram no prompt do Resumo. Uma área que falha
// vira "indisponível" e não derruba as outras.
// =====================================================================

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using MyFinance.API.Ia.Fatos;
using MyFinance.API.Ia.Provedores;
using Prompts = MyFinance.API.Ia.Especialistas.Especialistas;

namespace MyFinance.API.Ia;

public class AnalistaIA(
    IProvedorIA provedor,
    Prompts prompts,
    IMemoryCache cache,
    ChamadasEmAndamento emAndamento,
    IOptionsMonitor<AnaliseOpcoes> analiseOpcoes,
    IOptionsMonitor<ConversaOpcoes> conversaOpcoes,
    IOptionsMonitor<DeepSeekOpcoes> modeloOpcoes,
    TimeProvider relogio,
    ILogger<AnalistaIA> log)
{
    public bool Configurado => provedor.Configurado;

    public int TamanhoMaximoDaPergunta => conversaOpcoes.CurrentValue.TamanhoMaximoDaPergunta;

    public async Task<Analise> AnalisarAsync(string secao, ContextoFinanceiro contexto, CancellationToken ct)
    {
        var hoje = Hoje();
        var chave = ChaveDoCache(secao, contexto, hoje);
        if (cache.TryGetValue(chave, out Analise? salva) && salva is not null)
        {
            log.LogInformation("Análise de {Secao} servida do cache", secao);
            return salva;
        }

        if (secao == "resumo" && analiseOpcoes.CurrentValue.ResumoUsaEspecialistas)
            return await AnalisarResumoAsync(chave, contexto, hoje, ct);

        // A geração compartilhada não usa o ct de quem pediu primeiro: se ele
        // desistir, os outros que esperam o mesmo resultado não são afetados.
        // Cada pedido só para de ESPERAR quando o próprio ct é cancelado.
        var geracao = emAndamento.ObterOuIniciar(chave, () => GerarEGuardarAsync(chave, secao, contexto, hoje));
        return await geracao.WaitAsync(ct);
    }

    /// <summary>Fan-in: 4 áreas em paralelo → destaques → chamada final do Resumo.</summary>
    private async Task<Analise> AnalisarResumoAsync(string chave, ContextoFinanceiro contexto, DateOnly hoje, CancellationToken ct)
    {
        var areas = await Task.WhenAll(DivisorDeContexto.Dividir(contexto)
            .Select(async parte => (Secao: parte.Key, Analise: await AreaOuNada(parte.Key, parte.Value, ct))));

        var completo = areas.All(a => a.Analise is not null);
        var bloco = prompts.BlocoDasAreas(areas);

        // Resumo parcial: chave própria na deduplicação e fora do cache, para
        // a próxima visita tentar de novo a área que falhou.
        var geracao = emAndamento.ObterOuIniciar(completo ? chave : chave + ":parcial",
            () => GerarEGuardarAsync(chave, "resumo", contexto, hoje, extra: bloco, guardar: completo));
        return await geracao.WaitAsync(ct);
    }

    private async Task<Analise?> AreaOuNada(string secao, ContextoFinanceiro contexto, CancellationToken ct)
    {
        try
        {
            return await AnalisarAsync(secao, contexto, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning("Análise de {Secao} falhou dentro do Resumo ({Erro})", secao, e.GetType().Name);
            return null;
        }
    }

    public async Task<string> ConversarAsync(string secao, ContextoFinanceiro contexto, IEnumerable<Mensagem> historico, string pergunta, CancellationToken ct)
    {
        var hoje = Hoje();
        var mensagens = new List<MensagemIA>
        {
            new("system", prompts.SistemaConversa(secao, hoje)),
            new("user", prompts.MensagemDeFatos(CalculadoraDeFatos.Montar(contexto))),
            new("assistant", prompts.AberturaDaConversa),
        };
        foreach (var m in historico.TakeLast(conversaOpcoes.CurrentValue.MensagensDeHistorico))
        {
            if (string.IsNullOrWhiteSpace(m.Texto)) continue;
            mensagens.Add(new(m.Autor == "ia" ? "assistant" : "user", m.Texto));
        }
        mensagens.Add(new("user", pergunta.Trim()));

        var cronometro = Stopwatch.StartNew();
        var texto = await provedor.CompletarAsync(mensagens, json: false, ct);
        log.LogInformation("Resposta de conversa em {Secao} gerada em {Ms} ms", secao, cronometro.ElapsedMilliseconds);
        return ValidadorDeAnalise.LimparTexto(texto);
    }

    /// <summary>
    /// Chave do cache: seção + dia + modelo + versão do prompt + dados.
    /// Trocar o modelo ou editar o system_prompt.json invalida as análises antigas.
    /// </summary>
    public string ChaveDoCache(string secao, ContextoFinanceiro contexto, DateOnly hoje) =>
        $"analise:{secao}:{hoje:yyyy-MM-dd}:{modeloOpcoes.CurrentValue.Modelo}:{prompts.Versao()}:{Hash(contexto)}";

    private async Task<Analise> GerarEGuardarAsync(
        string chave, string secao, ContextoFinanceiro contexto, DateOnly hoje, string? extra = null, bool guardar = true)
    {
        var opcoes = analiseOpcoes.CurrentValue;
        var fatos = prompts.MensagemDeFatos(CalculadoraDeFatos.Montar(contexto));
        var mensagens = new List<MensagemIA>
        {
            new("system", prompts.SistemaAnalise(secao, hoje)),
            new("user", extra is null ? fatos : $"{fatos}\n\n{extra}"),
        };
        var metas = contexto.Metas?.Select(m => m.Nome).ToList() ?? [];

        var cronometro = Stopwatch.StartNew();
        for (var tentativa = 0; ; tentativa++)
        {
            try
            {
                var json = await provedor.CompletarAsync(mensagens, json: true, CancellationToken.None);
                var analise = ValidadorDeAnalise.Validar(json, metas, hoje, relogio.GetUtcNow().UtcDateTime, opcoes, secao);
                log.LogInformation("Análise de {Secao} gerada em {Ms} ms", secao, cronometro.ElapsedMilliseconds);
                if (guardar && opcoes.CacheMinutos > 0)
                    cache.Set(chave, analise, TimeSpan.FromMinutes(opcoes.CacheMinutos));
                return analise;
            }
            catch (Exception e) when (e is FormatoInvalidoException or RespostaVaziaException && tentativa < opcoes.TentativasExtras)
            {
                log.LogWarning("Análise de {Secao} veio em formato inválido; tentando de novo", secao);
            }
        }
    }

    private DateOnly Hoje() => DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);

    private static string Hash(ContextoFinanceiro contexto) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(contexto))));
}
