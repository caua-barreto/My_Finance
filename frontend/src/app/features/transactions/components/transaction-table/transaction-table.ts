// =====================================================================
// TRANSACTION TABLE (tabela de transações)
//
// O QUE FAZ: lista os lançamentos já filtrados pelo painel (período e
//            categoria). Aqui ficam só os ajustes da própria tabela:
//              - busca pelo nome
//              - ordenação ao clicar no cabeçalho
// USADO POR: transactions-panel
//
// Uso:  <app-tabela-transacoes [transactions]="..." [periodTotal]="..." [unit]="..." />
// =====================================================================

import { DatePipe } from '@angular/common';
import { Component, computed, input, signal } from '@angular/core';
import { normalizeText } from '../../../../shared/text.utils';
import { categoryOf, displayAmount, sumAmounts } from '../../data/transaction-calculations';
import { DisplayUnit, Transaction } from '../../models/transaction.model';

type Column = 'date' | 'name' | 'category' | 'amount';

interface Sorting {
  column: Column;
  ascending: boolean;
}

/** Colunas na ordem em que aparecem. */
const COLUMNS: { id: Column; label: string }[] = [
  { id: 'date', label: 'Data' },
  { id: 'name', label: 'Nome' },
  { id: 'category', label: 'Categoria' },
  { id: 'amount', label: 'Valor' },
];

/** Compara duas transações pela coluna escolhida (resultado negativo = "a" vem antes). */
function compare(a: Transaction, b: Transaction, column: Column): number {
  switch (column) {
    case 'date':
      return a.date.localeCompare(b.date);
    case 'amount':
      return a.amount - b.amount;
    case 'name':
      return (a.description ?? '').localeCompare(b.description ?? '', 'pt-BR');
    case 'category':
      return categoryOf(a).localeCompare(categoryOf(b), 'pt-BR');
  }
}

@Component({
  selector: 'app-tabela-transacoes',
  imports: [DatePipe],
  templateUrl: './transaction-table.html',
  styleUrl: './transaction-table.css',
})
export class TransactionTable {
  // ---------- Entradas ----------
  readonly transactions = input.required<Transaction[]>();
  readonly periodTotal = input(0); // base do %, vem do painel
  readonly unit = input<DisplayUnit>('amount');

  // ---------- Estado local da tabela ----------
  protected readonly search = signal('');
  /** Começa pelos lançamentos mais recentes. */
  protected readonly sorting = signal<Sorting>({ column: 'date', ascending: false });

  /** Disponíveis no template. */
  protected readonly columns = COLUMNS;
  protected readonly displayAmount = displayAmount;
  protected readonly categoryOf = categoryOf;

  /** Linhas exibidas: busca pelo nome e depois ordenação. */
  protected readonly rows = computed(() => {
    const term = normalizeText(this.search());
    const found = term
      ? this.transactions().filter((t) => normalizeText(t.description ?? '').includes(term))
      : this.transactions();

    const { column, ascending } = this.sorting();
    // [...lista] cria uma cópia: sort() alteraria o array que veio do painel
    return [...found].sort((a, b) => compare(a, b, column) * (ascending ? 1 : -1));
  });

  /** Soma das linhas visíveis (para o rodapé). */
  protected readonly rowsTotal = computed(() => sumAmounts(this.rows()));

  /**
   * Clique no cabeçalho: na mesma coluna inverte a direção; em outra coluna,
   * texto começa de A a Z e números/datas começam do maior.
   */
  protected sortBy(column: Column): void {
    this.sorting.update((current) =>
      current.column === column
        ? { column, ascending: !current.ascending }
        : { column, ascending: column === 'name' || column === 'category' },
    );
  }

  /** Informa aos leitores de tela qual coluna está ordenada. */
  protected ariaSort(column: Column): 'ascending' | 'descending' | 'none' {
    const { column: current, ascending } = this.sorting();
    if (current !== column) return 'none';
    return ascending ? 'ascending' : 'descending';
  }

  /** Seta ao lado do título da coluna ordenada. */
  protected sortArrow(column: Column): string {
    const { column: current, ascending } = this.sorting();
    if (current !== column) return '';
    return ascending ? '↑' : '↓';
  }

  protected onSearch(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
  }
}
