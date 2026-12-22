// =====================================================================
// GRÁFICO POR CATEGORIA
//
// Mostra quanto cada categoria pesa no período, em barras (padrão) ou pizza.
// Feito só com CSS, sem biblioteca de gráficos.
//
// Clicar numa categoria avisa o painel (output "selecionar"), que filtra a
// tabela por ela. Clicar de novo desfaz.
//
// Uso:  <app-grafico-categorias [totais]="..." [unidade]="..."
//                               [selecionada]="..." (selecionar)="..." />
// =====================================================================

import { Component, computed, input, output, signal } from '@angular/core';
import { TotalCategoria, Unidade } from '../../models/transaction.model';
import { exibir, formatarReais } from '../../data/transaction-calculations';

/** Uma fatia da pizza: a categoria mais a cor que ela recebe. */
interface Fatia extends TotalCategoria {
  cor: string;
  clicavel: boolean; // "Outros" junta várias categorias, então não filtra
}

/** Quantas categorias a pizza mostra antes de juntar o resto em "Outros". */
const MAX_FATIAS = 5;

/** Cores da pizza, tiradas da paleta do app (a última é para "Outros"). */
const CORES_PIZZA = ['#1f7a4d', '#56b483', '#a9dcbd', '#0f4d30', '#86c9a3', '#d3ddd6'];

@Component({
  selector: 'app-grafico-categorias',
  templateUrl: './category-chart.html',
  styleUrl: './category-chart.css',
})
export class GraficoCategorias {
  // ---------- Entradas ----------
  readonly totais = input.required<TotalCategoria[]>(); // já vem ordenado do maior para o menor
  readonly unidade = input<Unidade>('valor');
  readonly selecionada = input<string | null>(null);

  // ---------- Saída ----------
  readonly selecionar = output<string>();

  /** Formato escolhido aqui mesmo: só muda o visual, não os dados. */
  protected readonly formato = signal<'barras' | 'pizza'>('barras');

  /** Funções disponíveis no template. */
  protected readonly exibir = exibir;
  protected readonly formatarReais = formatarReais;

  /** Soma de todas as categorias: base do %. */
  protected readonly total = computed(() => this.totais().reduce((s, t) => s + t.valor, 0));

  /** Maior categoria: a barra dela ocupa 100% e as outras são proporcionais. */
  private readonly maior = computed(() => this.totais()[0]?.valor ?? 0);

  /** Largura da barra, em %, relativa à maior categoria. */
  protected larguraDa(valor: number): number {
    return this.maior() ? (valor / this.maior()) * 100 : 0;
  }

  /** As maiores categorias + "Outros" com o restante. */
  protected readonly fatias = computed<Fatia[]>(() => {
    const principais = this.totais().slice(0, MAX_FATIAS);
    const resto = this.totais().slice(MAX_FATIAS);

    const lista: Omit<Fatia, 'cor'>[] = principais.map((t) => ({ ...t, clicavel: true }));

    if (resto.length) {
      lista.push({
        categoria: `Outros (${resto.length})`,
        valor: resto.reduce((s, t) => s + t.valor, 0),
        percentual: resto.reduce((s, t) => s + t.percentual, 0),
        clicavel: false,
      });
    }

    return lista.map((fatia, i) => ({ ...fatia, cor: CORES_PIZZA[i] }));
  });

  /**
   * Fundo da pizza com conic-gradient: cada fatia ocupa do % onde a anterior
   * terminou até o seu próprio fim. Com uma categoria escolhida, as outras
   * ficam apagadas.
   */
  protected readonly fundoPizza = computed(() => {
    const escolhida = this.selecionada();
    let inicio = 0;

    const partes = this.fatias().map((fatia) => {
      const fim = inicio + fatia.percentual;
      const apagada = escolhida && fatia.categoria !== escolhida;
      const cor = apagada ? `color-mix(in srgb, ${fatia.cor} 22%, #ffffff)` : fatia.cor;
      const trecho = `${cor} ${inicio}% ${fim}%`;
      inicio = fim;
      return trecho;
    });

    return partes.length ? `conic-gradient(${partes.join(', ')})` : 'var(--cor-broto)';
  });
}
