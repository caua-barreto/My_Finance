// =====================================================================
// FILTROS DE TRANSAÇÕES
//
// Barra com período, categoria e unidade (R$ ou %).
// Não guarda estado próprio: lê e altera os filtros do painel via model().
//
// Uso:  <app-filtros-transacoes [(filtros)]="filtros" [meses]="..." [categorias]="..." />
// =====================================================================

import { Component, input, model } from '@angular/core';
import { Filtros } from '../../models/transaction.model';
import { nomeMes } from '../../data/transaction-calculations';

@Component({
  selector: 'app-filtros-transacoes',
  templateUrl: './transaction-filters.html',
  styleUrl: './transaction-filters.css',
})
export class FiltrosTransacoes {
  /** model = input + output juntos: permite o [(filtros)] no pai. */
  readonly filtros = model.required<Filtros>();

  /** Opções dos seletores, calculadas pelo painel a partir dos dados. */
  readonly meses = input<string[]>([]);
  readonly categorias = input<string[]>([]);

  /** Deixa a função disponível no template. */
  protected readonly nomeMes = nomeMes;

  /** Altera um campo dos filtros e mantém os outros como estavam. */
  protected alterar<K extends keyof Filtros>(campo: K, valor: Filtros[K]): void {
    this.filtros.update((atual) => ({ ...atual, [campo]: valor }));
  }

  /** Lê o valor de um <select> ou <input> a partir do evento. */
  protected valorDe(evento: Event): string {
    return (evento.target as HTMLInputElement | HTMLSelectElement).value;
  }
}
