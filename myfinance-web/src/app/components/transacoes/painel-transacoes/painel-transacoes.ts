// =====================================================================
// PAINEL DE TRANSAÇÕES (componente "pai")
//
// Uso:  <app-painel-transacoes tipo="despesa" titulo="Despesas" />
//       <app-painel-transacoes tipo="receita" titulo="Receitas" />
//
// Responsabilidades:
//   1. buscar as transações na API
//   2. guardar os filtros (um só estado para a página inteira)
//   3. calcular o que cada filho recebe
//
// Os filhos não buscam nada nem guardam filtros: só recebem dados (input)
// e avisam o que o usuário fez (output / model). Por isso dá para usar o
// mesmo painel em Receitas e Despesas.
//
//   Painel ──filtros──►  FiltrosTransacoes
//          ──totais───►  GraficoCategorias ──clique na categoria──► Painel
//          ──lista────►  TabelaTransacoes
// =====================================================================

import { Component, computed, inject, input, signal } from '@angular/core';
import { FiltrosTransacoes } from '../filtros-transacoes/filtros-transacoes';
import { GraficoCategorias } from '../grafico-categorias/grafico-categorias';
import { TabelaTransacoes } from '../tabela-transacoes/tabela-transacoes';
import { CODIGO_API, Filtros, TipoTransacao, Transacao } from '../transacao.model';
import {
  categoriaDe,
  chaveMes,
  estaNoPeriodo,
  formatarReais,
  somar,
  totaisPorCategoria,
} from '../transacoes.calculos';
import { TransacoesService } from '../transacoes.service';

type Estado = 'carregando' | 'pronto' | 'erro';

@Component({
  selector: 'app-painel-transacoes',
  imports: [FiltrosTransacoes, GraficoCategorias, TabelaTransacoes],
  templateUrl: './painel-transacoes.html',
  styleUrl: './painel-transacoes.css',
})
export class PainelTransacoes {
  // ---------- Entradas (vêm da página) ----------
  readonly tipo = input.required<TipoTransacao>();
  readonly titulo = input.required<string>();

  private readonly service = inject(TransacoesService);

  // ---------- Estado ----------
  protected readonly estado = signal<Estado>('carregando');
  private readonly todas = signal<Transacao[]>([]);

  /** Filtros da página. Começa no mês atual, em reais, sem categoria. */
  protected readonly filtros = signal<Filtros>({
    periodo: chaveMes(new Date()),
    de: '',
    ate: '',
    categoria: null,
    unidade: 'valor',
  });

  // ---------- Derivados (recalculam sozinhos quando algo muda) ----------

  /** Só as transações do tipo desta página. */
  private readonly doTipo = computed(() =>
    this.todas().filter((t) => t.type === CODIGO_API[this.tipo()]),
  );

  /** Meses que têm lançamentos (mais o mês atual), do mais recente ao mais antigo. */
  protected readonly meses = computed(() => {
    const chaves = new Set(this.doTipo().map((t) => t.date.slice(0, 7)));
    chaves.add(chaveMes(new Date()));
    return [...chaves].sort().reverse();
  });

  /** Categorias existentes, em ordem alfabética. */
  protected readonly categorias = computed(() =>
    [...new Set(this.doTipo().map(categoriaDe))].sort((a, b) => a.localeCompare(b, 'pt-BR')),
  );

  /**
   * Transações do período, SEM o filtro de categoria.
   * O gráfico usa esta lista para continuar mostrando todas as categorias,
   * com a escolhida em destaque.
   */
  protected readonly noPeriodo = computed(() =>
    this.doTipo().filter((t) => estaNoPeriodo(t, this.filtros())),
  );

  /** Total do período: base de todos os percentuais. */
  protected readonly totalPeriodo = computed(() => somar(this.noPeriodo()));
  protected readonly totalFormatado = computed(() => formatarReais(this.totalPeriodo()));

  /** Somas por categoria para o gráfico. */
  protected readonly porCategoria = computed(() => totaisPorCategoria(this.noPeriodo()));

  /** Período + categoria: o que a tabela mostra. */
  protected readonly paraTabela = computed(() => {
    const categoria = this.filtros().categoria;
    return categoria
      ? this.noPeriodo().filter((t) => categoriaDe(t) === categoria)
      : this.noPeriodo();
  });

  constructor() {
    this.carregar();
  }

  // ---------- Ações ----------

  /** Busca as transações na API (também usado pelo botão "Tentar de novo"). */
  protected carregar(): void {
    this.estado.set('carregando');
    this.service.listar().subscribe({
      next: (lista) => {
        this.todas.set(lista);
        this.estado.set('pronto');
      },
      error: (erro) => {
        console.error('Falha ao buscar transações', erro);
        this.estado.set('erro');
      },
    });
  }

  /** Clique em uma categoria do gráfico: filtra por ela, ou limpa se já estava escolhida. */
  protected alternarCategoria(categoria: string): void {
    this.filtros.update((f) => ({
      ...f,
      categoria: f.categoria === categoria ? null : categoria,
    }));
  }
}
