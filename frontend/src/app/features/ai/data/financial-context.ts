// =====================================================================
// CONTEXTO FINANCEIRO
//
// O "retrato" dos dados que a IA recebe para analisar uma aba.
// Cada página monta só as partes que importam para ela.
// Este objeto é exatamente o corpo que será enviado para a API de IA.
//
// Fan-in do Resumo: o backend separa o contexto do Resumo em um contexto
// por área (MyFinance.API/Ia/DivisorDeContexto.cs) e reaproveita o cache
// das abas. Para isso os textos de período precisam bater com o backend:
//   metas.ts → 'os últimos 3 meses'   ·   investimentos.ts → 'a carteira atual'
// =====================================================================

import { Ativo, Indicadores, Meta } from '../../../core/models';
import { TotalClasse, rendimentoDe } from '../../investments/data/portfolio.service';
import { CODIGO_API, TotalCategoria, Transacao } from '../../transactions/models/transaction.model';
import { chaveMes, deslocarMes, somar, totaisPorCategoria } from '../../transactions/data/transaction-calculations';

export interface ResumoTransacoes {
  total: number;
  quantidade: number;
  porCategoria: TotalCategoria[];
  /** Período anterior para comparação; null quando não faz sentido (ex.: "Tudo"). */
  anterior: { total: number; porCategoria: TotalCategoria[] } | null;
}

export interface MetaNoContexto {
  nome: string;
  alvo: number;
  guardado: number;
  prazo: string;
  mesesRestantes: number;
}

export interface CarteiraNoContexto {
  patrimonio: number;
  investido: number;
  rentabilidade: number; // %
  classes: TotalClasse[];
  ativos: { nome: string; classe: string; atual: number; rendimento: number }[];
}

export interface ContextoFinanceiro {
  periodo: string; // como aparece no texto: 'dez/26', 'os últimos 3 meses'
  /** Presente quando o período é o mês atual, que ainda não terminou. */
  mesEmAndamento?: { dia: number; diasNoMes: number };
  receitas?: ResumoTransacoes;
  despesas?: ResumoTransacoes;
  /** Média de (receitas − despesas) nos últimos meses fechados. */
  sobraMediaMensal?: number;
  despesaMediaMensal?: number;
  metas?: MetaNoContexto[];
  perfil?: string;
  carteira?: CarteiraNoContexto;
  indicadores?: Indicadores | null;
}

// ---------- Peças do contexto ----------

export function resumirTransacoes(atuais: Transacao[], anteriores: Transacao[] | null): ResumoTransacoes {
  return {
    total: somar(atuais),
    quantidade: atuais.length,
    porCategoria: totaisPorCategoria(atuais),
    anterior: anteriores ? { total: somar(anteriores), porCategoria: totaisPorCategoria(anteriores) } : null,
  };
}

/** Se o mês 'AAAA-MM' é o atual, diz em que dia dele estamos. */
export function andamentoDoMes(mes: string, hoje = new Date()): ContextoFinanceiro['mesEmAndamento'] {
  if (mes !== chaveMes(hoje)) return undefined;
  const diasNoMes = new Date(hoje.getFullYear(), hoje.getMonth() + 1, 0).getDate();
  return { dia: hoje.getDate(), diasNoMes };
}

/** Lançamentos de um tipo num mês 'AAAA-MM'. */
export function doMes(lista: Transacao[], mes: string, tipo: 'receita' | 'despesa'): Transacao[] {
  return lista.filter((t) => t.type === CODIGO_API[tipo] && t.date.startsWith(mes));
}

/**
 * Médias mensais dos últimos `meses` meses FECHADOS (sem contar o mês atual,
 * que ainda está no meio).
 */
export function mediasMensais(lista: Transacao[], mesAtual: string, meses = 3) {
  let receitas = 0;
  let despesas = 0;
  for (let i = 1; i <= meses; i++) {
    const mes = deslocarMes(mesAtual, -i);
    receitas += somar(doMes(lista, mes, 'receita'));
    despesas += somar(doMes(lista, mes, 'despesa'));
  }
  return { sobra: (receitas - despesas) / meses, despesa: despesas / meses };
}

/** Meses entre hoje e o prazo 'AAAA-MM' (mínimo 1). */
export function mesesAte(prazo: string, hoje = new Date()): number {
  const [ano, mes] = prazo.split('-').map(Number);
  return Math.max(1, (ano - hoje.getFullYear()) * 12 + (mes - 1 - hoje.getMonth()));
}

export function metasNoContexto(metas: Meta[], hoje = new Date()): MetaNoContexto[] {
  return metas.map((m) => ({
    nome: m.nome,
    alvo: m.alvo,
    guardado: m.guardado,
    prazo: m.prazo,
    mesesRestantes: mesesAte(m.prazo, hoje),
  }));
}

export function carteiraNoContexto(
  ativos: Ativo[],
  classes: TotalClasse[],
  patrimonio: number,
  investido: number,
  rentabilidade: number,
): CarteiraNoContexto {
  return {
    patrimonio,
    investido,
    rentabilidade,
    classes,
    ativos: ativos.map((a) => ({ nome: a.nome, classe: a.classe, atual: a.atual, rendimento: rendimentoDe(a) })),
  };
}
