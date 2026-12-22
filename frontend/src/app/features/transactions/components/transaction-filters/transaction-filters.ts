// =====================================================================
// TRANSACTION FILTERS (filtros de transações)
//
// O QUE FAZ: barra com período, categoria e unidade (R$ ou %).
//            Não guarda estado próprio: lê e altera os filtros do painel
//            via model().
// USADO POR: transactions-panel
//
// Uso:  <app-transaction-filters [(filters)]="filters" [months]="..." [categories]="..." />
// =====================================================================

import { Component, input, model } from '@angular/core';
import { monthLabel } from '../../../../shared/date.utils';
import { FilterState } from '../../models/transaction.model';

@Component({
  selector: 'app-transaction-filters',
  templateUrl: './transaction-filters.html',
  styleUrl: './transaction-filters.css',
})
export class TransactionFilters {
  /** model = input + output juntos: permite o [(filtros)] no pai. */
  readonly filters = model.required<FilterState>();

  /** Opções dos seletores, calculadas pelo painel a partir dos dados. */
  readonly months = input<string[]>([]);
  readonly categories = input<string[]>([]);

  /** Deixa a função disponível no template. */
  protected readonly monthLabel = monthLabel;

  /** Altera um campo dos filtros e mantém os outros como estavam. */
  protected change<K extends keyof FilterState>(field: K, value: FilterState[K]): void {
    this.filters.update((current) => ({ ...current, [field]: value }));
  }

  /** Lê o valor de um <select> ou <input> a partir do evento. */
  protected inputValue(event: Event): string {
    return (event.target as HTMLInputElement | HTMLSelectElement).value;
  }
}
