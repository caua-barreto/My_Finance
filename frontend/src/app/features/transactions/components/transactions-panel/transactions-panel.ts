// =====================================================================
// TRANSACTIONS PANEL (painel de transações, componente "pai")
//
// O QUE FAZ:
//   1. busca as transações na API
//   2. guarda os filtros (um só estado para a página inteira)
//   3. calcula o que cada filho recebe
// USADO POR: expenses e income
//
// Uso:  <app-transactions-panel kind="despesa" title="Despesas" />
//
// FLUXO:
//   TransactionsPanel ──filters──► TransactionFilters
//                     ──totals───► CategoryChart ──clique na categoria──► painel
//                     ──lista────► TransactionTable
//                     ──context──► AnalysisBlock (IA)
//
// Os filhos não buscam nada nem guardam filtros: só recebem dados (input)
// e avisam o que o usuário fez (output / model). Por isso dá para usar o
// mesmo painel em Receitas e Despesas.
// =====================================================================

import { Component, computed, inject, input, signal } from '@angular/core';
import { formatCurrency } from '../../../../shared/currency.utils';
import { monthKey, monthLabel, shiftMonth } from '../../../../shared/date.utils';
import { AnalysisBlock } from '../../../ai/components/analysis-block/analysis-block';
import { monthProgress, summarizeTransactions } from '../../../ai/data/financial-context';
import { FinancialContext } from '../../../ai/models/financial-context.model';
import { categoryOf, isInPeriod, sumAmounts, totalsByCategory } from '../../data/transaction-calculations';
import { TransactionsService } from '../../data/transactions.service';
import { FilterState, Transaction, TRANSACTION_KIND, TRANSACTION_TYPE_CODE, TransactionKind } from '../../models/transaction.model';
import { AddTransaction } from '../add-transaction/add-transaction';
import { CategoryChart } from '../category-chart/category-chart';
import { TransactionFilters } from '../transaction-filters/transaction-filters';
import { TransactionTable } from '../transaction-table/transaction-table';

type LoadState = 'loading' | 'ready' | 'error';

@Component({
  selector: 'app-transactions-panel',
  imports: [TransactionFilters, CategoryChart, TransactionTable, AnalysisBlock, AddTransaction],
  templateUrl: './transactions-panel.html',
  styleUrl: './transactions-panel.css',
})
export class TransactionsPanel {
  // ---------- Entradas (vêm da página) ----------
  readonly kind = input.required<TransactionKind>();
  readonly title = input.required<string>();
  /** Mostra o botão "+ Adicionar" (hoje só em Despesas). */
  readonly canAdd = input(false);

  private readonly service = inject(TransactionsService);

  // ---------- Estado ----------
  protected readonly state = signal<LoadState>('loading');
  /** O que veio da API (ou dos dados de exemplo). */
  private readonly base = signal<Transaction[]>([]);
  /** Base + lançamentos criados nesta sessão. */
  private readonly all = computed(() => this.service.merge(this.base()));

  /** Mensagem curta de confirmação ("Despesa adicionada"). */
  protected readonly notice = signal('');
  private noticeTimer?: ReturnType<typeof setTimeout>;

  /** Filtros da página. Começa no mês atual, em reais, sem categoria. */
  protected readonly filters = signal<FilterState>({
    period: monthKey(new Date()),
    from: '',
    to: '',
    category: null,
    unit: 'amount',
  });

  // ---------- Derivados (recalculam sozinhos quando algo muda) ----------

  /** Só as transações do tipo desta página. */
  private readonly ofKind = computed(() =>
    this.all().filter((t) => t.type === TRANSACTION_TYPE_CODE[this.kind()]),
  );

  /** Meses que têm lançamentos (mais o mês atual), do mais recente ao mais antigo. */
  protected readonly months = computed(() => {
    const keys = new Set(this.ofKind().map((t) => t.date.slice(0, 7)));
    keys.add(monthKey(new Date()));
    return [...keys].sort().reverse();
  });

  /** Categorias existentes, em ordem alfabética. */
  protected readonly categories = computed(() =>
    [...new Set(this.ofKind().map(categoryOf))].sort((a, b) => a.localeCompare(b, 'pt-BR')),
  );

  /**
   * Transações do período, SEM o filtro de categoria.
   * O gráfico usa esta lista para continuar mostrando todas as categorias,
   * com a escolhida em destaque.
   */
  protected readonly inPeriod = computed(() =>
    this.ofKind().filter((t) => isInPeriod(t, this.filters())),
  );

  /** Total do período: base de todos os percentuais. */
  protected readonly periodTotal = computed(() => sumAmounts(this.inPeriod()));
  protected readonly formattedTotal = computed(() => formatCurrency(this.periodTotal()));

  /** Complemento do título, ex.: "em dez/26" ou "nos últimos 3 meses". */
  protected readonly periodDescription = computed(() => {
    const period = this.filters().period;
    switch (period) {
      case 'all':
        return 'no total';
      case 'last-3-months':
        return 'nos últimos 3 meses';
      case 'custom':
        return 'no período escolhido';
      default:
        return `em ${monthLabel(period)}`;
    }
  });

  /** Seção da IA correspondente a esta página. */
  protected readonly section = computed(() => (this.kind() === TRANSACTION_KIND.income ? 'receitas' : 'despesas'));

  /**
   * O que a IA analisa: o período filtrado (sem o filtro de categoria),
   * comparado ao mês anterior quando o período é um mês específico.
   */
  protected readonly context = computed<FinancialContext | null>(() => {
    if (this.state() !== 'ready') return null;
    const period = this.filters().period;
    const isMonth = /^\d{4}-\d{2}$/.test(period);
    const previousTransactions = isMonth
      ? this.ofKind().filter((t) => t.date.startsWith(shiftMonth(period, -1)))
      : null;
    const summary = summarizeTransactions(this.inPeriod(), previousTransactions);

    const names: Record<string, string> = {
      all: 'todo o histórico',
      'last-3-months': 'os últimos 3 meses',
      custom: 'o período escolhido',
    };
    const name = isMonth ? monthLabel(period) : names[period];

    const base = { period: name, monthInProgress: isMonth ? monthProgress(period) : undefined };
    return this.kind() === TRANSACTION_KIND.income ? { ...base, income: summary } : { ...base, expenses: summary };
  });

  /** Somas por categoria para o gráfico. */
  protected readonly byCategory = computed(() => totalsByCategory(this.inPeriod()));

  /** Período + categoria: o que a tabela mostra. */
  protected readonly forTable = computed(() => {
    const category = this.filters().category;
    return category
      ? this.inPeriod().filter((t) => categoryOf(t) === category)
      : this.inPeriod();
  });

  constructor() {
    this.load();
  }

  // ---------- Ações ----------

  /** Busca as transações na API (também usado pelo botão "Tentar de novo"). */
  protected load(): void {
    this.state.set('loading');
    this.service.list().subscribe({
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

  /** Depois de adicionar: confirma e garante que o lançamento apareça no período. */
  protected onAdded(transaction: Transaction): void {
    const month = transaction.date.slice(0, 7);
    const { period } = this.filters();
    if (/^\d{4}-\d{2}$/.test(period) && period !== month) {
      this.filters.update((f) => ({ ...f, period: month }));
    }
    this.notice.set(`${this.kind() === TRANSACTION_KIND.expense ? 'Despesa adicionada' : 'Receita adicionada'}: ${transaction.description}`);
    clearTimeout(this.noticeTimer);
    this.noticeTimer = setTimeout(() => this.notice.set(''), 4000);
  }

  protected onImported(count: number): void {
    this.notice.set(`${count} ${count === 1 ? 'lançamento importado' : 'lançamentos importados'} do extrato.`);
    clearTimeout(this.noticeTimer);
    this.noticeTimer = setTimeout(() => this.notice.set(''), 4000);
  }

  /** Clique em uma categoria do gráfico: filtra por ela, ou limpa se já estava escolhida. */
  protected toggleCategory(category: string): void {
    this.filters.update((f) => ({
      ...f,
      category: f.category === category ? null : category,
    }));
  }
}
