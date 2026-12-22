// =====================================================================
// OVERVIEW PAGE (aba Resumo, a principal)
//
// O QUE FAZ: mostra os indicadores no topo, a análise da IA sobre o mês
//            inteiro (receitas, despesas, metas e investimentos) e os
//            destaques curtos (insights) que ela escolheu.
//
// FLUXO:
//   transações + carteira + indicadores ─► context ─► AnalysisBlock ─► insights
// =====================================================================

import { Component, computed, inject, signal } from '@angular/core';
import { monthKey, monthLabel, shiftMonth } from '../../shared/date.utils';
import { AiText } from '../ai/components/ai-text/ai-text';
import { AnalysisBlock } from '../ai/components/analysis-block/analysis-block';
import { AnalystService } from '../ai/data/analyst.service';
import { monthlyAverages, monthProgress, summarizeGoals, summarizePortfolio, summarizeTransactions, transactionsOfMonth } from '../ai/data/financial-context';
import { INSIGHT_TONE } from '../ai/models/analysis.model';
import { FinancialContext } from '../ai/models/financial-context.model';
import { GoalsService } from '../goals/data/goals.service';
import { IndicatorsService } from '../indicators/data/indicators.service';
import { PortfolioService } from '../investments/data/portfolio.service';
import { TransactionsService } from '../transactions/data/transactions.service';
import { Transaction, TRANSACTION_KIND, TransactionKind } from '../transactions/models/transaction.model';

@Component({
  imports: [AnalysisBlock, AiText],
  selector: 'app-relatorio',
  styleUrl: './overview.css',
  templateUrl: './overview.html',
})
export class Overview {
  private readonly transactions = inject(TransactionsService);
  private readonly goals = inject(GoalsService);
  private readonly portfolio = inject(PortfolioService);
  private readonly analyst = inject(AnalystService);
  private readonly indicatorsService = inject(IndicatorsService);
  protected readonly indicators = this.indicatorsService.values;

  private readonly today = new Date();
  private readonly month = monthKey(this.today);
  protected readonly todayLabel = this.today.toLocaleDateString('pt-BR', { day: 'numeric', month: 'long' });

  private readonly base = signal<Transaction[] | null>(null);
  protected readonly state = signal<'loading' | 'ready' | 'error'>('loading');
  private readonly all = computed(() => {
    const base = this.base();
    return base ? this.transactions.merge(base) : null;
  });

  /**
   * Tudo o que a IA precisa para falar do mês. Fica null (nada vai para a IA)
   * até as três fontes responderem: transações, carteira e indicadores.
   * Se a carteira falhar, ela sai do contexto em vez de ir zerada.
   */
  protected readonly context = computed<FinancialContext | null>(() => {
    const all = this.all();
    if (!all || this.portfolio.loading() || !this.indicatorsService.ready()) return null;

    const previousMonth = shiftMonth(this.month, -1);
    const averages = monthlyAverages(all, this.month);
    const ofMonth = (month: string, kind: TransactionKind) => transactionsOfMonth(all, month, kind);
    const c = this.portfolio;

    return {
      period: monthLabel(this.month),
      monthInProgress: monthProgress(this.month, this.today),
      income: summarizeTransactions(ofMonth(this.month, TRANSACTION_KIND.income), ofMonth(previousMonth, TRANSACTION_KIND.income)),
      expenses: summarizeTransactions(ofMonth(this.month, TRANSACTION_KIND.expense), ofMonth(previousMonth, TRANSACTION_KIND.expense)),
      averageMonthlySurplus: averages.surplus,
      averageMonthlyExpenses: averages.expenses,
      goals: summarizeGoals(this.goals.goals()),
      profile: this.goals.profile(),
      portfolio: c.error() ? undefined : summarizePortfolio(c.assets(), c.classes(), c.netWorth(), c.invested(), c.returnPercentage()),
      indicators: this.indicators(),
    };
  });

  /** Constante disponível no template. */
  protected readonly TONE = INSIGHT_TONE;

  /** Insights da última análise do Resumo. */
  protected readonly insights = computed(() => this.analyst.analyses().resumo?.analysis.insights ?? []);

  constructor() {
    this.load();
  }

  /**
   * Busca as transações (também usado pelo "Tentar de novo"). Uma falha vira
   * estado de erro: antes virava lista vazia e a IA analisava R$ 0,00.
   */
  protected load(): void {
    this.state.set('loading');
    this.transactions.list().subscribe({
      next: (list) => {
        this.base.set(list);
        this.state.set('ready');
      },
      error: (error) => {
        console.error('Falha ao buscar transações', error);
        this.state.set('error');
      },
    });
  }

  /** Número com duas casas no padrão brasileiro; '—' quando o indicador não veio. */
  protected decimal(value: number | null): string {
    return value === null ? '—' : value.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }
}
