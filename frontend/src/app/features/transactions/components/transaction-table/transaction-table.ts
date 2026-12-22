// =====================================================================
// TABELA DE TRANSAÇÕES
//
// Lista os lançamentos já filtrados pelo painel (período e categoria).
// Aqui ficam só os ajustes da própria tabela:
//   - busca pelo nome
//   - ordenação ao clicar no cabeçalho
//
// Uso:  <app-tabela-transacoes [transacoes]="..." [totalPeriodo]="..." [unidade]="..." />
// =====================================================================

import { DatePipe } from '@angular/common';
import { Component, computed, input, signal } from '@angular/core';
import { Transacao, Unidade } from '../../models/transaction.model';
import { categoriaDe, exibir, normalizar, somar } from '../../data/transaction-calculations';

type Coluna = 'data' | 'nome' | 'categoria' | 'valor';

interface Ordem {
  coluna: Coluna;
  crescente: boolean;
}

/** Colunas na ordem em que aparecem. */
const COLUNAS: { id: Coluna; rotulo: string }[] = [
  { id: 'data', rotulo: 'Data' },
  { id: 'nome', rotulo: 'Nome' },
  { id: 'categoria', rotulo: 'Categoria' },
  { id: 'valor', rotulo: 'Valor' },
];

/** Compara duas transações pela coluna escolhida (resultado negativo = "a" vem antes). */
function comparar(a: Transacao, b: Transacao, coluna: Coluna): number {
  switch (coluna) {
    case 'data':
      return a.date.localeCompare(b.date);
    case 'valor':
      return a.amount - b.amount;
    case 'nome':
      return (a.description ?? '').localeCompare(b.description ?? '', 'pt-BR');
    case 'categoria':
      return categoriaDe(a).localeCompare(categoriaDe(b), 'pt-BR');
  }
}

@Component({
  selector: 'app-tabela-transacoes',
  imports: [DatePipe],
  templateUrl: './transaction-table.html',
  styleUrl: './transaction-table.css',
})
export class TabelaTransacoes {
  // ---------- Entradas ----------
  readonly transacoes = input.required<Transacao[]>();
  readonly totalPeriodo = input(0); // base do %, vem do painel
  readonly unidade = input<Unidade>('valor');

  // ---------- Estado local da tabela ----------
  protected readonly busca = signal('');
  /** Começa pelos lançamentos mais recentes. */
  protected readonly ordem = signal<Ordem>({ coluna: 'data', crescente: false });

  /** Disponíveis no template. */
  protected readonly colunas = COLUNAS;
  protected readonly exibir = exibir;
  protected readonly categoriaDe = categoriaDe;

  /** Linhas exibidas: busca pelo nome e depois ordenação. */
  protected readonly linhas = computed(() => {
    const termo = normalizar(this.busca());
    const encontradas = termo
      ? this.transacoes().filter((t) => normalizar(t.description ?? '').includes(termo))
      : this.transacoes();

    const { coluna, crescente } = this.ordem();
    // [...lista] cria uma cópia: sort() alteraria o array que veio do painel
    return [...encontradas].sort((a, b) => comparar(a, b, coluna) * (crescente ? 1 : -1));
  });

  /** Soma das linhas visíveis (para o rodapé). */
  protected readonly totalLinhas = computed(() => somar(this.linhas()));

  /**
   * Clique no cabeçalho: na mesma coluna inverte a direção; em outra coluna,
   * texto começa de A a Z e números/datas começam do maior.
   */
  protected ordenarPor(coluna: Coluna): void {
    this.ordem.update((atual) =>
      atual.coluna === coluna
        ? { coluna, crescente: !atual.crescente }
        : { coluna, crescente: coluna === 'nome' || coluna === 'categoria' },
    );
  }

  /** Informa aos leitores de tela qual coluna está ordenada. */
  protected ariaSort(coluna: Coluna): 'ascending' | 'descending' | 'none' {
    const { coluna: atual, crescente } = this.ordem();
    if (atual !== coluna) return 'none';
    return crescente ? 'ascending' : 'descending';
  }

  /** Seta ao lado do título da coluna ordenada. */
  protected seta(coluna: Coluna): string {
    const { coluna: atual, crescente } = this.ordem();
    if (atual !== coluna) return '';
    return crescente ? '↑' : '↓';
  }

  protected aoBuscar(evento: Event): void {
    this.busca.set((evento.target as HTMLInputElement).value);
  }
}
