// Carteira de investimentos: ativos e totais derivados.
// Por enquanto vem dos dados de exemplo; a rota GET /api/investments
// do backend entra aqui quando o frontend for ligado à API.

import { Injectable, computed, signal } from '@angular/core';
import { ATIVOS_DE_EXEMPLO } from './exemplo';
import { Ativo, ClasseAtivo } from './modelos';

export interface TotalClasse {
  classe: ClasseAtivo;
  valor: number;
  percentual: number; // de 0 a 100
}

/** Rentabilidade de um ativo, em %. */
export function rendimentoDe(ativo: Ativo): number {
  return ativo.investido ? ((ativo.atual - ativo.investido) / ativo.investido) * 100 : 0;
}

@Injectable({ providedIn: 'root' })
export class CarteiraService {
  readonly ativos = signal<Ativo[]>(ATIVOS_DE_EXEMPLO);

  readonly patrimonio = computed(() => this.ativos().reduce((s, a) => s + a.atual, 0));
  readonly investido = computed(() => this.ativos().reduce((s, a) => s + a.investido, 0));
  readonly ganho = computed(() => this.patrimonio() - this.investido());
  readonly rentabilidade = computed(() =>
    this.investido() ? (this.ganho() / this.investido()) * 100 : 0,
  );

  /** Total por classe, da maior para a menor. */
  readonly classes = computed<TotalClasse[]>(() => {
    const somas = new Map<ClasseAtivo, number>();
    for (const a of this.ativos()) somas.set(a.classe, (somas.get(a.classe) ?? 0) + a.atual);
    const total = this.patrimonio();
    return [...somas]
      .map(([classe, valor]) => ({ classe, valor, percentual: total ? (valor / total) * 100 : 0 }))
      .sort((a, b) => b.valor - a.valor);
  });
}
