// =====================================================================
// CATEGORY CHART (gráfico por categoria)
//
// O QUE FAZ: mostra quanto cada categoria pesa no período, em barras
//            (padrão) ou pizza. Feito só com CSS, sem biblioteca.
// USADO POR: transactions-panel
//
// Clicar numa categoria avisa o painel (output "categorySelected"), que
// filtra a tabela por ela. Clicar de novo desfaz.
//
// Uso:  <app-grafico-categorias [totals]="..." [unit]="..."
//                               [selected]="..." (categorySelected)="..." />
// =====================================================================

import { Component, computed, input, output, signal } from '@angular/core';
import { formatCurrency } from '../../../../shared/currency.utils';
import { displayAmount } from '../../data/transaction-calculations';
import { CategoryTotal, DisplayUnit } from '../../models/transaction.model';

/** Uma fatia da pizza: a categoria mais a cor que ela recebe. */
interface Slice extends CategoryTotal {
  color: string;
  clickable: boolean; // "Outros" junta várias categorias, então não filtra
}

/** Quantas categorias a pizza mostra antes de juntar o resto em "Outros". */
const MAX_SLICES = 5;

/** Cores da pizza, tiradas da paleta do app (a última é para "Outros"). */
const PIE_COLORS = ['#1f7a4d', '#56b483', '#a9dcbd', '#0f4d30', '#86c9a3', '#d3ddd6'];

@Component({
  selector: 'app-grafico-categorias',
  templateUrl: './category-chart.html',
  styleUrl: './category-chart.css',
})
export class CategoryChart {
  // ---------- Entradas ----------
  readonly totals = input.required<CategoryTotal[]>(); // já vem ordenado do maior para o menor
  readonly unit = input<DisplayUnit>('amount');
  readonly selected = input<string | null>(null);

  // ---------- Saída ----------
  readonly categorySelected = output<string>();

  /** Formato escolhido aqui mesmo: só muda o visual, não os dados. */
  protected readonly format = signal<'bars' | 'pie'>('bars');

  /** Funções disponíveis no template. */
  protected readonly displayAmount = displayAmount;
  protected readonly formatCurrency = formatCurrency;

  /** Soma de todas as categorias: base do %. */
  protected readonly total = computed(() => this.totals().reduce((s, t) => s + t.amount, 0));

  /** Maior categoria: a barra dela ocupa 100% e as outras são proporcionais. */
  private readonly largest = computed(() => this.totals()[0]?.amount ?? 0);

  /** Largura da barra, em %, relativa à maior categoria. */
  protected barWidth(amount: number): number {
    return this.largest() ? (amount / this.largest()) * 100 : 0;
  }

  /** As maiores categorias + "Outros" com o restante. */
  protected readonly slices = computed<Slice[]>(() => {
    const mainTotals = this.totals().slice(0, MAX_SLICES);
    const rest = this.totals().slice(MAX_SLICES);

    const list: Omit<Slice, 'color'>[] = mainTotals.map((t) => ({ ...t, clickable: true }));

    if (rest.length) {
      list.push({
        category: `Outros (${rest.length})`,
        amount: rest.reduce((s, t) => s + t.amount, 0),
        percentage: rest.reduce((s, t) => s + t.percentage, 0),
        clickable: false,
      });
    }

    return list.map((slice, i) => ({ ...slice, color: PIE_COLORS[i] }));
  });

  /**
   * Fundo da pizza com conic-gradient: cada fatia ocupa do % onde a anterior
   * terminou até o seu próprio fim. Com uma categoria escolhida, as outras
   * ficam apagadas.
   */
  protected readonly pieBackground = computed(() => {
    const chosen = this.selected();
    let start = 0;

    const parts = this.slices().map((slice) => {
      const end = start + slice.percentage;
      const isDimmed = chosen && slice.category !== chosen;
      const color = isDimmed ? `color-mix(in srgb, ${slice.color} 22%, #ffffff)` : slice.color;
      const segment = `${color} ${start}% ${end}%`;
      start = end;
      return segment;
    });

    return parts.length ? `conic-gradient(${parts.join(', ')})` : 'var(--cor-broto)';
  });
}
