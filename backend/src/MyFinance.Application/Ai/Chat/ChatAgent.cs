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
using Microsoft.Extensions.Options;
using MyFinance.Application.Ai.Analysis;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Facts;
using MyFinance.Application.Ai.Options;
using MyFinance.Application.Ai.Prompts;
using MyFinance.Application.Proposals.Dtos;

namespace MyFinance.Application.Ai.Chat;

public record RespostaDoAgente(string Texto, List<Proposta> Propostas);

public class AgenteDoChat(
    ExecutorDeFerramentas ferramentas,
    IProvedorIA provedor,
    Especialistas prompts,
    IOptionsMonitor<SystemPromptOpcoes> textos,
    IOptionsMonitor<ConversaOpcoes> conversaOpcoes,
    TimeProvider relogio,
    ILogger<AgenteDoChat> log)
{
    public const int MaximoDeRodadas = 4;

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

            var resposta = await provedor.CompletarComFerramentasAsync(mensagens, DefinicaoDasFerramentas.Ferramentas, ct);
            if (resposta.Chamadas.Count == 0)
                return Terminar(resposta.Texto ?? "", propostas, secao, rodada, cronometro);

            mensagens.Add(new("assistant", resposta.Texto ?? "", resposta.Chamadas));
            foreach (var chamada in resposta.Chamadas)
                mensagens.Add(new("tool", await ferramentas.ExecutarAsync(chamada, propostas, hoje, ct), IdDaChamada: chamada.Id));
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
}
