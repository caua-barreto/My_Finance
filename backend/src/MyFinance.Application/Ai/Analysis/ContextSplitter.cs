// =====================================================================
// DIVISOR DE CONTEXTO (fan-in do Resumo)
//
// O contexto do Resumo já traz tudo: receitas e despesas do mês, metas,
// perfil, carteira e indicadores. Aqui ele é separado em 4 contextos de
// área, no MESMO formato que cada aba envia. Assim a sub-análise do
// Resumo e a análise da aba têm a mesma chave de cache: quem já abriu
// Despesas não paga de novo por ela no Resumo (e vice-versa).
//
// Os textos de período abaixo precisam bater com o frontend:
//   metas.ts         → periodo: 'os últimos 3 meses'
//   investimentos.ts → periodo: 'a carteira atual'
// Se não baterem, nada quebra: só se perde o reaproveitamento do cache.
// =====================================================================

using MyFinance.Application.Ai.Dtos;

namespace MyFinance.Application.Ai.Analysis;

public static class DivisorDeContexto
{
    public const string PeriodoDasMetas = "os últimos 3 meses";
    public const string PeriodoDaCarteira = "a carteira atual";

    /// <summary>Contexto de cada área presente no contexto do Resumo.</summary>
    public static Dictionary<string, ContextoFinanceiro> Dividir(ContextoFinanceiro resumo)
    {
        var areas = new Dictionary<string, ContextoFinanceiro>();

        if (resumo.Receitas is not null)
            areas["receitas"] = new ContextoFinanceiro(resumo.Periodo, resumo.MesEmAndamento, Receitas: resumo.Receitas);

        if (resumo.Despesas is not null)
            areas["despesas"] = new ContextoFinanceiro(resumo.Periodo, resumo.MesEmAndamento, Despesas: resumo.Despesas);

        if (resumo.Metas is not null)
            areas["metas"] = new ContextoFinanceiro(PeriodoDasMetas,
                SobraMediaMensal: resumo.SobraMediaMensal,
                DespesaMediaMensal: resumo.DespesaMediaMensal,
                Metas: resumo.Metas,
                Perfil: resumo.Perfil);

        if (resumo.Carteira is not null)
            areas["investimentos"] = new ContextoFinanceiro(PeriodoDaCarteira,
                Carteira: resumo.Carteira,
                Indicadores: resumo.Indicadores);

        return areas;
    }
}
