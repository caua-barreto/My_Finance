// =====================================================================
// CALCULADORA DE FATOS
//
// Regra do produto: o C# faz as contas, o modelo só escreve.
// Aqui o contexto vira uma "folha de fatos" em texto, com cada número
// já calculado e formatado em pt-BR. O prompt manda o modelo copiar
// esses números e nunca calcular nada por conta própria.
// =====================================================================

using System.Globalization;
using System.Text;
using MyFinance.Application.Ai.Dtos;

namespace MyFinance.Application.Ai.Facts;

public static class CalculadoraDeFatos
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    // ---------- Formatação ----------

    public static string Reais(decimal valor) =>
        (valor < 0 ? "-R$ " : "R$ ") + Math.Abs(valor).ToString("N2", PtBr);

    public static string Pct(decimal valor, bool comSinal = false)
    {
        var texto = Math.Abs(valor).ToString("0.#", PtBr) + "%";
        if (!comSinal) return (valor < 0 ? "-" : "") + texto;
        return valor switch { > 0 => "+" + texto, < 0 => "-" + texto, _ => texto };
    }

    /// <summary>Variação percentual de `anterior` para `atual`; null se não há base.</summary>
    public static decimal? Variacao(decimal atual, decimal anterior) =>
        anterior == 0 ? null : Math.Round((atual - anterior) / anterior * 100, 1);

    /// <summary>Aporte por mês para completar a meta no prazo.</summary>
    public static decimal AporteMensal(MetaNoContexto meta) =>
        Math.Max(0, meta.Alvo - meta.Guardado) / Math.Max(1, meta.MesesRestantes);

    // ---------- Folha de fatos ----------

    public static string Montar(ContextoFinanceiro ctx)
    {
        var f = new StringBuilder();
        f.AppendLine($"Período analisado: {ctx.Periodo}");

        if (ctx.MesEmAndamento is { } andamento)
            f.AppendLine($"O mês ainda está em andamento: dia {andamento.Dia} de {andamento.DiasNoMes}. " +
                         "Comparações com o mês anterior completo NÃO são justas; use as comparações proporcionais abaixo.");

        if (ctx.Receitas is not null) Transacoes(f, "RECEITAS", ctx.Receitas, ctx.MesEmAndamento);
        if (ctx.Despesas is not null) Transacoes(f, "DESPESAS", ctx.Despesas, ctx.MesEmAndamento);

        if (ctx.Receitas is not null && ctx.Despesas is not null)
        {
            var saldo = ctx.Receitas.Total - ctx.Despesas.Total;
            f.AppendLine();
            f.AppendLine($"Saldo do período (receitas - despesas): {Reais(saldo)}");
            if (ctx.Receitas.Total > 0)
                f.AppendLine($"Parcela da receita que sobrou: {Pct(Math.Round(saldo / ctx.Receitas.Total * 100, 1))}");
        }

        if (ctx.SobraMediaMensal is not null || ctx.DespesaMediaMensal is not null)
        {
            f.AppendLine();
            f.AppendLine("MÉDIAS DOS ÚLTIMOS 3 MESES FECHADOS");
            if (ctx.SobraMediaMensal is { } s) f.AppendLine($"- Sobra média por mês: {Reais(s)}");
            if (ctx.DespesaMediaMensal is { } d) f.AppendLine($"- Despesa média por mês: {Reais(d)}");
        }

        if (ctx.Metas is not null) Metas(f, ctx.Metas, ctx.SobraMediaMensal);

        if (!string.IsNullOrWhiteSpace(ctx.Perfil))
        {
            f.AppendLine();
            f.AppendLine("SOBRE O USUÁRIO (escrito por ele):");
            f.AppendLine(ctx.Perfil.Trim());
        }

        if (ctx.Carteira is not null) Carteira(f, ctx.Carteira);

        if (ctx.Indicadores is { } ind && (ind.Dolar ?? ind.Selic ?? ind.Ipca ?? ind.Igpm) is not null)
        {
            f.AppendLine();
            f.AppendLine("INDICADORES ECONÔMICOS");
            // indicador indisponível não entra: melhor omitir que mandar zero
            if (ind.Dolar is { } dolar) f.AppendLine($"- Dólar: {Reais(dolar)}");
            if (ind.Selic is { } selic) f.AppendLine($"- Selic: {Pct(selic)} ao ano");
            if (ind.Ipca is { } ipca) f.AppendLine($"- IPCA acumulado em 12 meses: {Pct(ipca)}");
            if (ind.Igpm is { } igpm) f.AppendLine($"- IGP-M acumulado em 12 meses: {Pct(igpm)}");
        }

        return f.ToString().TrimEnd();
    }

    private static void Transacoes(StringBuilder f, string titulo, ResumoTransacoes r, MesEmAndamento? andamento)
    {
        f.AppendLine();
        f.AppendLine(titulo);
        f.AppendLine($"- Total: {Reais(r.Total)} em {r.Quantidade} lançamento(s)");

        var anteriores = r.Anterior?.PorCategoria.ToDictionary(c => c.Categoria, c => c.Valor) ?? [];

        if (r.Anterior is { } ant)
        {
            f.AppendLine($"- Período anterior completo: {Reais(ant.Total)}");
            if (andamento is null)
            {
                if (Variacao(r.Total, ant.Total) is { } v)
                    f.AppendLine($"- Variação contra o período anterior: {Pct(v, true)} ({Reais(r.Total - ant.Total)})");
            }
            else
            {
                var fracao = (decimal)andamento.Dia / andamento.DiasNoMes;
                var proporcional = Math.Round(ant.Total * fracao, 2);
                f.AppendLine($"- Mês anterior até o mesmo dia (proporcional): {Reais(proporcional)}");
                if (Variacao(r.Total, proporcional) is { } v)
                    f.AppendLine($"- Ritmo contra o mês anterior, na mesma altura: {Pct(v, true)}");
                var projecao = Math.Round(r.Total / fracao, 2);
                f.AppendLine($"- Projeção para o mês inteiro, se o ritmo seguir (ESTIMATIVA): {Reais(projecao)}");
            }
        }

        if (r.PorCategoria.Count > 0)
        {
            f.AppendLine("- Por categoria (maior para menor):");
            foreach (var c in r.PorCategoria.OrderByDescending(c => c.Valor))
            {
                var linha = $"  - {c.Categoria}: {Reais(c.Valor)} ({Pct(Math.Round(c.Percentual, 1))} do total)";
                if (andamento is null && anteriores.TryGetValue(c.Categoria, out var antes))
                {
                    var v = Variacao(c.Valor, antes);
                    linha += v is null ? "" : $"; antes {Reais(antes)}, variação {Pct(v.Value, true)}";
                }
                else if (andamento is null && r.Anterior is not null)
                {
                    linha += "; categoria NOVA (não aparecia no período anterior)";
                }
                f.AppendLine(linha);
            }
        }

        if (r.Anterior is not null)
        {
            var atuais = r.PorCategoria.Select(c => c.Categoria).ToHashSet();
            var sumiram = r.Anterior.PorCategoria.Where(c => !atuais.Contains(c.Categoria)).ToList();
            if (sumiram.Count > 0)
                f.AppendLine("- Sem lançamentos agora (tinham no período anterior): " +
                             string.Join(", ", sumiram.Select(c => $"{c.Categoria} ({Reais(c.Valor)} antes)")));
        }
    }

    private static void Metas(StringBuilder f, List<MetaNoContexto> metas, decimal? sobra)
    {
        f.AppendLine();
        f.AppendLine("METAS ATUAIS");
        if (metas.Count == 0)
        {
            f.AppendLine("- Nenhuma meta cadastrada.");
            return;
        }

        decimal aporteTotal = 0;
        foreach (var m in metas)
        {
            var concluida = m.Alvo > 0 ? Math.Round(m.Guardado / m.Alvo * 100, 1) : 0;
            var aporte = AporteMensal(m);
            aporteTotal += aporte;
            f.AppendLine($"- {m.Nome}: guardado {Reais(m.Guardado)} de {Reais(m.Alvo)} ({Pct(concluida)} concluída); " +
                         $"faltam {Reais(Math.Max(0, m.Alvo - m.Guardado))}; prazo {m.Prazo} ({m.MesesRestantes} meses); " +
                         $"precisa de {Reais(Math.Round(aporte, 2))} por mês");
        }

        f.AppendLine($"- Soma dos aportes mensais necessários: {Reais(Math.Round(aporteTotal, 2))}");
        if (sobra is { } s)
        {
            var diferenca = s - aporteTotal;
            f.AppendLine(diferenca >= 0
                ? $"- A sobra média ({Reais(s)}) COBRE os aportes, com folga de {Reais(Math.Round(diferenca, 2))} por mês"
                : $"- A sobra média ({Reais(s)}) NÃO COBRE os aportes: faltam {Reais(Math.Round(-diferenca, 2))} por mês");
        }
    }

    private static void Carteira(StringBuilder f, CarteiraNoContexto c)
    {
        f.AppendLine();
        f.AppendLine("CARTEIRA DE INVESTIMENTOS");
        f.AppendLine($"- Patrimônio atual: {Reais(c.Patrimonio)}; total investido: {Reais(c.Investido)}; " +
                     $"ganho: {Reais(c.Patrimonio - c.Investido)} ({Pct(Math.Round(c.Rentabilidade, 1), true)})");

        if (c.Classes.Count > 0)
        {
            f.AppendLine("- Alocação por classe:");
            foreach (var k in c.Classes.OrderByDescending(k => k.Valor))
                f.AppendLine($"  - {k.Classe}: {Reais(k.Valor)} ({Pct(Math.Round(k.Percentual, 1))})");
            var maior = c.Classes.MaxBy(k => k.Percentual)!;
            f.AppendLine($"- Maior concentração: {maior.Classe}, com {Pct(Math.Round(maior.Percentual, 1))} da carteira");
        }

        if (c.Ativos.Count > 0)
        {
            f.AppendLine("- Ativos:");
            foreach (var a in c.Ativos.OrderByDescending(a => a.Rendimento))
                f.AppendLine($"  - {a.Nome} ({a.Classe}): {Reais(a.Atual)}, rendimento {Pct(Math.Round(a.Rendimento, 1), true)}");
            var negativos = c.Ativos.Where(a => a.Rendimento < 0).Select(a => a.Nome).ToList();
            f.AppendLine(negativos.Count > 0
                ? $"- Ativos no negativo: {string.Join(", ", negativos)}"
                : "- Nenhum ativo no negativo.");
        }
    }
}
