// =====================================================================
// FINANCIAL CONTEXT BUILDERS (peças do contexto)
//
// O QUE FAZ: funções puras que resumem transações, metas e carteira no
//            formato que a IA recebe.
// USADO POR: overview, transactions-panel, goals e investments, que juntam
//            as peças no FinancialContext de cada aba.
// =====================================================================

import { monthKey, shiftMonth } from '../../../shared/date.utils';
import { Goal } from '../../goals/models/goal.model';
import { Asset, AssetClassTotal, assetReturn } from '../../investments/models/asset.model';
import { sumAmounts, totalsByCategory } from '../../transactions/data/transaction-calculations';
import { TRANSACTION_KIND, TRANSACTION_TYPE_CODE, Transaction, TransactionKind } from '../../transactions/models/transaction.model';
import { GoalContext, MonthInProgress, PortfolioContext, TransactionSummary } from '../models/financial-context.model';

export function summarizeTransactions(current: Transaction[], previous: Transaction[] | null): TransactionSummary {
  return {
    total: sumAmounts(current),
    count: current.length,
    byCategory: totalsByCategory(current),
    previous: previous ? { total: sumAmounts(previous), byCategory: totalsByCategory(previous) } : null,
  };
}

/** Se o mês 'AAAA-MM' é o atual, diz em que dia dele estamos. */
export function monthProgress(month: string, today = new Date()): MonthInProgress | undefined {
  if (month !== monthKey(today)) return undefined;
  const daysInMonth = new Date(today.getFullYear(), today.getMonth() + 1, 0).getDate();
  return { day: today.getDate(), daysInMonth };
}

/** Lançamentos de um lado (receita ou despesa) num mês 'AAAA-MM'. */
export function transactionsOfMonth(transactions: Transaction[], month: string, kind: TransactionKind): Transaction[] {
  return transactions.filter((t) => t.type === TRANSACTION_TYPE_CODE[kind] && t.date.startsWith(month));
}

/**
 * Médias mensais dos últimos `months` meses FECHADOS (sem contar o mês atual,
 * que ainda está no meio).
 */
export function monthlyAverages(transactions: Transaction[], currentMonth: string, months = 3) {
  let income = 0;
  let expenses = 0;
  for (let i = 1; i <= months; i++) {
    const month = shiftMonth(currentMonth, -i);
    income += sumAmounts(transactionsOfMonth(transactions, month, TRANSACTION_KIND.income));
    expenses += sumAmounts(transactionsOfMonth(transactions, month, TRANSACTION_KIND.expense));
  }
  return { surplus: (income - expenses) / months, expenses: expenses / months };
}

/** Meses entre hoje e o prazo 'AAAA-MM' (mínimo 1). */
export function monthsUntil(deadline: string, today = new Date()): number {
  const [year, month] = deadline.split('-').map(Number);
  return Math.max(1, (year - today.getFullYear()) * 12 + (month - 1 - today.getMonth()));
}

export function summarizeGoals(goals: Goal[], today = new Date()): GoalContext[] {
  return goals.map((goal) => ({
    name: goal.name,
    target: goal.target,
    saved: goal.saved,
    deadline: goal.deadline,
    monthsLeft: monthsUntil(goal.deadline, today),
  }));
}

export function summarizePortfolio(
  assets: Asset[],
  classes: AssetClassTotal[],
  netWorth: number,
  invested: number,
  returnPercentage: number,
): PortfolioContext {
  return {
    netWorth,
    invested,
    returnPercentage,
    classes,
    assets: assets.map((asset) => ({
      name: asset.name,
      assetClass: asset.assetClass,
      currentValue: asset.currentValue,
      returnPercentage: assetReturn(asset),
    })),
  };
}
