// =====================================================================
// ESPECIALISTAS
//
// Um "especialista" por aba: as mesmas regras gerais + o foco da seção.
// O texto vem de system_prompt.json (raiz do repositório); aqui só se
// monta o prompt. A lista de seções fica no código porque define quais
// valores as rotas aceitam.
// =====================================================================

using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Ai.Options;

namespace MyFinance.Application.Ai.Prompts;

public class Especialistas(IOptionsMonitor<SystemPromptOpcoes> prompts)
{
    public static readonly IReadOnlySet<string> Secoes =
        new HashSet<string> { "resumo", "receitas", "despesas", "metas", "investimentos" };

    private SystemPromptOpcoes P => prompts.CurrentValue;

    public string SistemaAnalise(string secao, DateOnly hoje) =>
        Montar(secao, hoje, P.FormatoAnalise);

    public string SistemaConversa(string secao, DateOnly hoje) =>
        Montar(secao, hoje, P.FormatoConversa);

    public string MensagemDeFatos(string folha) => $"{P.CabecalhoDosFatos}\n\n{folha}";

    public string AberturaDaConversa => P.AberturaDaConversa;

    private static readonly Dictionary<string, string> NomesDasAreas = new()
    {
        ["receitas"] = "Receitas",
        ["despesas"] = "Despesas",
        ["metas"] = "Metas",
        ["investimentos"] = "Investimentos",
    };

    /// <summary>
    /// Bloco que o Resumo recebe com o que cada área concluiu (fan-in).
    /// Área com null = a análise dela falhou.
    /// </summary>
    public string BlocoDasAreas(IEnumerable<(string Secao, Analise? Analise)> areas)
    {
        var linhas = new List<string> { P.CabecalhoDasAreas, "" };
        foreach (var (secao, analise) in areas.OrderBy(a => a.Secao))
        {
            var nome = NomesDasAreas.GetValueOrDefault(secao, secao);
            if (analise is null)
            {
                linhas.Add($"{nome}: análise indisponível agora.");
                continue;
            }
            // Sem destaques (modelo não preencheu): usa o primeiro parágrafo.
            var destaques = analise.ParaOResumo is { Count: > 0 } d ? d : analise.Topicos.Take(1).ToList();
            linhas.Add($"{nome}:");
            linhas.AddRange(destaques.Select(x => $"- {x}"));
        }
        return string.Join("\n", linhas);
    }

    /// <summary>Muda sempre que o texto dos prompts muda (usada na chave do cache).</summary>
    public string Versao()
    {
        var p = P;
        var texto = string.Join("\u0001",
            SystemPromptOpcoes.Juntar(p.Regras),
            string.Join("\u0002", p.Secoes.OrderBy(s => s.Key).Select(s => s.Key + "=" + SystemPromptOpcoes.Juntar(s.Value))),
            SystemPromptOpcoes.Juntar(p.FormatoAnalise),
            p.CabecalhoDosFatos,
            p.CabecalhoDasAreas);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto)))[..16];
    }

    private string Montar(string secao, DateOnly hoje, List<string> formato) =>
        $"{SystemPromptOpcoes.Juntar(P.Regras)}\nHoje é {hoje:yyyy-MM-dd}.\n\n" +
        $"{SystemPromptOpcoes.Juntar(P.Secoes[secao])}\n{SystemPromptOpcoes.Juntar(formato)}";
}
