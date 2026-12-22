// =====================================================================
// GOALS PAGE (aba Metas)
//
// O QUE FAZ:
//   1. "Sobre você": texto livre que a IA usa como contexto.
//   2. Análise da IA, com metas sugeridas (o usuário aceita ou descarta).
//   3. Metas atuais: guardar valor, criar e remover.
//
// Tudo fica salvo no navegador (GoalsService).
// =====================================================================

import { Component, computed, inject, signal } from '@angular/core';
import { persistedSignal } from '../../core/persisted-signal';
import { formatCurrency } from '../../shared/currency.utils';
import { MONTH_NAMES, monthKey, monthKeyFromNow } from '../../shared/date.utils';
import { normalizeText } from '../../shared/text.utils';
import { AiText } from '../ai/components/ai-text/ai-text';
import { AnalysisBlock } from '../ai/components/analysis-block/analysis-block';
import { AnalystService } from '../ai/data/analyst.service';
import { monthlyAverages, monthsUntil, summarizeGoals } from '../ai/data/financial-context';
import { SuggestedGoal } from '../ai/models/analysis.model';
import { FinancialContext } from '../ai/models/financial-context.model';
import { TransactionsService } from '../transactions/data/transactions.service';
import { Transaction } from '../transactions/models/transaction.model';
import { GoalsService } from './data/goals.service';
import { Goal } from './models/goal.model';

@Component({
  selector: 'app-goals',
  imports: [AnalysisBlock, AiText],
  styleUrl: './goals.css',
  templateUrl: './goals.html',
})
export class Goals {
  private readonly service = inject(GoalsService);
  private readonly transactions = inject(TransactionsService);
  private readonly analyst = inject(AnalystService);

  protected readonly formatCurrency = formatCurrency;
  protected readonly round = Math.round;

  protected readonly goals = this.service.goals;
  protected readonly profile = this.service.profile;
  protected readonly totalSaved = this.service.totalSaved;
  protected readonly totalTarget = this.service.totalTarget;

  /** Meta com o campo "guardar valor" aberto (só uma por vez). */
  protected readonly openGoalId = signal<number | null>(null);
  /** Meta esperando a confirmação de remoção. */
  protected readonly removingId = signal<number | null>(null);
  protected readonly creating = signal(false);

  /** Nomes das sugestões que o usuário descartou. */
  private readonly discarded = persistedSignal<string[]>('sugestoes-descartadas', []);

  // ---------- Totais ----------
  protected readonly completedCount = computed(() => this.goals().filter((goal) => goal.saved >= goal.target).length);
  protected readonly overallProgress = computed(() =>
    this.totalTarget() ? (this.totalSaved() / this.totalTarget()) * 100 : 0,
  );

  // ---------- Contexto para a IA ----------
  private readonly loadedTransactions = signal<Transaction[] | null>(null);
  protected readonly loadFailed = signal(false);

  protected readonly context = computed<FinancialContext | null>(() => {
    const base = this.loadedTransactions();
    if (!base) return null;
    const averages = monthlyAverages(this.transactions.merge(base), monthKey(new Date()));
    return {
      period: 'os últimos 3 meses',
      goals: summarizeGoals(this.goals()),
      profile: this.profile(),
      averageMonthlySurplus: averages.surplus,
      averageMonthlyExpenses: averages.expenses,
    };
  });

  /** Sugestões da última análise, sem as já criadas ou descartadas. */
  protected readonly suggestions = computed<SuggestedGoal[]>(() => {
    const all = this.analyst.analyses().metas?.analysis.suggestedGoals ?? [];
    const existing = new Set(this.goals().map((goal) => normalizeText(goal.name)));
    const discarded = new Set(this.discarded());
    return all.filter((s) => !existing.has(normalizeText(s.name)) && !discarded.has(s.name));
  });

  constructor() {
    this.load();
  }

  /** Uma falha vira aviso com "Tentar de novo" (antes virava lista vazia e a IA via sobra de R$ 0,00). */
  protected load(): void {
    this.loadFailed.set(false);
    this.transactions.list().subscribe({
      next: (list) => this.loadedTransactions.set(list),
      error: (error) => {
        console.error('Falha ao buscar transações', error);
        this.loadFailed.set(true);
      },
    });
  }

  // ---------- Por meta ----------
  protected percentage(goal: Goal): number {
    return Math.min(100, (goal.saved / goal.target) * 100);
  }

  protected remaining(goal: Goal): number {
    return Math.max(0, goal.target - goal.saved);
  }

  protected perMonth(goal: { target: number; saved: number; deadline: string }): number {
    return Math.max(0, goal.target - goal.saved) / monthsUntil(goal.deadline);
  }

  protected deadlineLabel(deadline: string): string {
    const [year, month] = deadline.split('-');
    return `${MONTH_NAMES[Number(month) - 1]}/${year}`;
  }

  // ---------- Ações ----------
  protected onProfileInput(event: Event): void {
    this.profile.set((event.target as HTMLTextAreaElement).value);
  }

  protected toggleField(id: number): void {
    this.openGoalId.update((current) => (current === id ? null : id));
  }

  protected addSavings(id: number, input: HTMLInputElement): void {
    this.service.addSavings(id, Number(input.value));
    this.openGoalId.set(null);
  }

  protected remove(id: number): void {
    this.service.remove(id);
    this.removingId.set(null);
  }

  protected accept(suggestion: SuggestedGoal): void {
    this.service.create({ name: suggestion.name, target: suggestion.target, deadline: suggestion.deadline, source: 'ia' });
  }

  protected discard(suggestion: SuggestedGoal): void {
    this.discarded.update((list) => [...list, suggestion.name]);
  }

  protected create(event: SubmitEvent): void {
    event.preventDefault();
    const form = event.target as HTMLFormElement;
    const formData = new FormData(form);
    const name = String(formData.get('name') ?? '').trim();
    const target = Number(formData.get('target'));
    const deadline = String(formData.get('deadline') ?? '') || monthKeyFromNow(12);
    if (!name || !(target > 0)) return;

    this.service.create({ name, target, deadline, source: 'manual' });
    form.reset();
    this.creating.set(false);
  }
}
