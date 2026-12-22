// =====================================================================
// CÁLCULOS E FORMATAÇÃO
//
// Funções puras (sem Angular): recebem dados e devolvem resultados.
// Ficam separadas dos componentes para serem reaproveitadas e testadas
// com facilidade.
// =====================================================================

import { Filtros, SEM_CATEGORIA, TotalCategoria, Transacao, Unidade } from '../models/transaction.model';

// ---------- Datas ----------

const NOMES_MESES = ['jan', 'fev', 'mar', 'abr', 'mai', 'jun', 'jul', 'ago', 'set', 'out', 'nov', 'dez'];

/** Data → chave do mês no formato 'AAAA-MM'. */
export function chaveMes(data: Date): string {
  return `${data.getFullYear()}-${String(data.getMonth() + 1).padStart(2, '0')}`;
}

/** Soma (ou subtrai) meses de uma chave 'AAAA-MM'. Ex.: ('2026-01', -1) → '2025-12'. */
export function deslocarMes(chave: string, quantos: number): string {
  const [ano, mes] = chave.split('-').map(Number);
  return chaveMes(new Date(ano, mes - 1 + quantos, 1));
}

/** Chave 'AAAA-MM' → nome curto, ex.: '2026-12' vira 'dez/26'. */
export function nomeMes(chave: string): string {
  const [ano, mes] = chave.split('-');
  return `${NOMES_MESES[Number(mes) - 1]}/${ano.slice(2)}`;
}

// ---------- Filtros ----------

/** Categoria da transação, com um nome padrão quando vier vazia. */
export function categoriaDe(transacao: Transacao): string {
  return transacao.category?.trim() || SEM_CATEGORIA;
}

/**
 * Diz se a transação está dentro do período escolhido.
 * As datas são comparadas como texto 'AAAA-MM-DD', que fica na ordem certa.
 */
export function estaNoPeriodo(transacao: Transacao, filtros: Filtros, hoje = new Date()): boolean {
  const dia = transacao.date.slice(0, 10);

  switch (filtros.periodo) {
    case 'tudo':
      return true;

    case 'ultimos-3': {
      // primeiro dia de dois meses atrás (o Date ajusta a virada de ano sozinho)
      const inicio = new Date(hoje.getFullYear(), hoje.getMonth() - 2, 1);
      return dia >= `${chaveMes(inicio)}-01`;
    }

    case 'personalizado':
      // datas vazias = sem limite daquele lado
      return (!filtros.de || dia >= filtros.de) && (!filtros.ate || dia <= filtros.ate);

    default:
      // um mês específico 'AAAA-MM'
      return dia.startsWith(filtros.periodo);
  }
}

/** Tira acentos e deixa minúsculo, para a busca achar "agua" em "Água". */
export function normalizar(texto: string): string {
  return texto.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase().trim();
}

// ---------- Somas ----------

/** Soma dos valores de uma lista de transações. */
export function somar(lista: Transacao[]): number {
  return lista.reduce((soma, transacao) => soma + transacao.amount, 0);
}

/** Total por categoria, da maior para a menor, com o % de cada uma. */
export function totaisPorCategoria(lista: Transacao[]): TotalCategoria[] {
  const somas = new Map<string, number>();
  for (const transacao of lista) {
    const categoria = categoriaDe(transacao);
    somas.set(categoria, (somas.get(categoria) ?? 0) + transacao.amount);
  }

  const total = somar(lista);

  return [...somas]
    .map(([categoria, valor]) => ({
      categoria,
      valor,
      percentual: total ? (valor / total) * 100 : 0,
    }))
    .sort((a, b) => b.valor - a.valor);
}

// ---------- Formatação ----------
// Intl é nativo do navegador: formata no padrão brasileiro sem configurar nada no Angular.

const REAIS = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const PORCENTAGEM = new Intl.NumberFormat('pt-BR', {
  style: 'percent',
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
});

/** 1234.5 → 'R$ 1.234,50' */
export function formatarReais(valor: number): string {
  return REAIS.format(valor);
}

/**
 * Mostra o valor na unidade escolhida.
 * Em %, o valor é comparado com "total" (o total do período).
 */
export function exibir(valor: number, total: number, unidade: Unidade): string {
  if (unidade === 'valor') return formatarReais(valor);
  return PORCENTAGEM.format(total ? valor / total : 0);
}
