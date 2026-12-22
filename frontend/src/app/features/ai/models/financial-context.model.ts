// =====================================================================
// FINANCIAL CONTEXT MODEL (contexto financeiro)
//
// O "retrato" dos dados que a IA recebe para analisar uma aba.
// Cada página monta só as partes que importam para ela.
//
// LEGENDA:
//   summary = resumo das transações de um período
//   surplus = sobra: receitas menos despesas
// =====================================================================

import type { Indicators } from '../../indicators/models/indicators.model';
import type { AssetClassTotal } from '../../investments/models/asset.model';
import type { CategoryTotal } from '../../transactions/models/transaction.model';

export interface TransactionSummary {
  total: number;
  count: number;
  byCategory: CategoryTotal[];
  /** Período anterior para comparação; null quando não faz sentido (ex.: "Tudo"). */
  previous: { total: number; byCategory: CategoryTotal[] } | null;
}

export interface MonthInProgress {
  day: number;
  daysInMonth: number;
}

export interface GoalContext {
  name: string;
  target: number;
  saved: number;
  deadline: string;
  monthsLeft: number;
}

export interface AssetContext {
  name: string;
  assetClass: string;
  currentValue: number;
  returnPercentage: number;
}

export interface PortfolioContext {
  netWorth: number;
  invested: number;
  returnPercentage: number; // %
  classes: AssetClassTotal[];
  assets: AssetContext[];
}

export interface FinancialContext {
  period: string; // como aparece no texto: 'dez/26', 'os últimos 3 meses'
  /** Presente quando o período é o mês atual, que ainda não terminou. */
  monthInProgress?: MonthInProgress;
  income?: TransactionSummary;
  expenses?: TransactionSummary;
  /** Média de (receitas − despesas) nos últimos meses fechados. */
  averageMonthlySurplus?: number;
  averageMonthlyExpenses?: number;
  goals?: GoalContext[];
  profile?: string;
  portfolio?: PortfolioContext;
  indicators?: Indicators | null;
}
