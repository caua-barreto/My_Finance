// =====================================================================
// TRANSACTION CALCULATIONS (cálculos de transações)
//
// Funções puras (sem Angular): recebem dados e devolvem resultados.
// Ficam separadas dos componentes para serem reaproveitadas e testadas
// com facilidade.
// =====================================================================

import { formatCurrency } from '../../../shared/currency.utils';
import { monthKey } from '../../../shared/date.utils';
import { CategoryTotal, DisplayUnit, FilterState, NO_CATEGORY, Transaction } from '../models/transaction.model';

// ---------- Filtros ----------

/** Categoria da transação, com um nome padrão quando vier vazia. */
export function categoryOf(transaction: Transaction): string {
  return transaction.category?.trim() || NO_CATEGORY;
}

/**
 * Diz se a transação está dentro do período escolhido.
 * As datas são comparadas como texto 'AAAA-MM-DD', que fica na ordem certa.
 */
export function isInPeriod(transaction: Transaction, filters: FilterState, today = new Date()): boolean {
  const day = transaction.date.slice(0, 10);

  switch (filters.period) {
    case 'all':
      return true;

    case 'last-3-months': {
      // primeiro dia de dois meses atrás (o Date ajusta a virada de ano sozinho)
      const start = new Date(today.getFullYear(), today.getMonth() - 2, 1);
      return day >= `${monthKey(start)}-01`;
    }

    case 'custom':
      // datas vazias = sem limite daquele lado
      return (!filters.from || day >= filters.from) && (!filters.to || day <= filters.to);

    default:
      // um mês específico 'AAAA-MM'
      return day.startsWith(filters.period);
  }
}

// ---------- Somas ----------

/** Soma dos valores de uma lista de transações. */
export function sumAmounts(transactions: Transaction[]): number {
  return transactions.reduce((sum, transaction) => sum + transaction.amount, 0);
}

/** Total por categoria, da maior para a menor, com o % de cada uma. */
export function totalsByCategory(transactions: Transaction[]): CategoryTotal[] {
  const sums = new Map<string, number>();
  for (const transaction of transactions) {
    const category = categoryOf(transaction);
    sums.set(category, (sums.get(category) ?? 0) + transaction.amount);
  }

  const total = sumAmounts(transactions);

  return [...sums]
    .map(([category, amount]) => ({
      category,
      amount,
      percentage: total ? (amount / total) * 100 : 0,
    }))
    .sort((a, b) => b.amount - a.amount);
}

// ---------- Formatação ----------

const PERCENTAGE = new Intl.NumberFormat('pt-BR', {
  style: 'percent',
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
});

/**
 * Mostra o valor na unidade escolhida.
 * Em %, o valor é comparado com "total" (o total do período).
 */
export function displayAmount(amount: number, total: number, unit: DisplayUnit): string {
  if (unit === 'amount') return formatCurrency(amount);
  return PERCENTAGE.format(total ? amount / total : 0);
}
