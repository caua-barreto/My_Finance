// Carteira de investimentos: ativos e totais derivados.
// Vem de GET /api/carteira, que junta o banco com as cotações (brapi e Yahoo).
// Com CARTEIRA_DE_EXEMPLO = true, usa os dados de exemplo.

import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { ATIVOS_DE_EXEMPLO, CARTEIRA_DE_EXEMPLO } from '../../../core/sample-mode';
import { Ativo, CLASSES_DE_ATIVO, ClasseAtivo } from '../../../core/models';
import { API } from '../../../core/api.config';

const ROTA_CARTEIRA = `${API}/carteira`;

/** Um item de GET /api/carteira. */
interface ItemDaCarteira {
  id: number;
  nome: string;
  ticker: string | null;
  classe: string;
  investido: number;
  precoAtual: number | null;
  atual: number;
  fonte: string;
  horario: string | null;
  desatualizada: boolean;
}

export interface TotalClasse {
  classe: ClasseAtivo;
  valor: number;
  percentual: number; // de 0 a 100
}

/** Rentabilidade de um ativo, em %. */
export function rendimentoDe(ativo: Ativo): number {
  return ativo.investido ? ((ativo.atual - ativo.investido) / ativo.investido) * 100 : 0;
}

/** Converte o item da API no Ativo usado pelas telas. */
export function ativoDaApi(item: ItemDaCarteira): Ativo {
  const classe = (CLASSES_DE_ATIVO as string[]).includes(item.classe) ? (item.classe as ClasseAtivo) : 'Ações';
  return {
    nome: item.nome,
    classe,
    investido: item.investido,
    atual: item.atual,
    ticker: item.ticker,
    precoAtual: item.precoAtual,
    fonte: item.fonte,
    horario: item.horario,
    desatualizada: item.desatualizada,
  };
}

@Injectable({ providedIn: 'root' })
export class CarteiraService {
  private readonly http = inject(HttpClient);

  readonly ativos = signal<Ativo[]>(CARTEIRA_DE_EXEMPLO ? ATIVOS_DE_EXEMPLO : []);
  readonly carregando = signal(!CARTEIRA_DE_EXEMPLO);
  /** Mensagem pronta para a tela, ou null. */
  readonly erro = signal<string | null>(null);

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

  constructor() {
    if (!CARTEIRA_DE_EXEMPLO) this.carregar();
  }

  /** Busca a carteira com as cotações do momento (o backend guarda cada preço por 30 min). */
  carregar(): void {
    this.carregando.set(true);
    this.erro.set(null);
    this.http.get<ItemDaCarteira[]>(ROTA_CARTEIRA).subscribe({
      next: (itens) => {
        this.ativos.set(itens.map(ativoDaApi));
        this.carregando.set(false);
      },
      error: (e: HttpErrorResponse) => {
        this.erro.set(
          e.status === 0
            ? 'Não foi possível falar com a API. Confira se o backend está rodando.'
            : 'Não foi possível carregar a carteira agora.',
        );
        this.carregando.set(false);
      },
    });
  }
}
