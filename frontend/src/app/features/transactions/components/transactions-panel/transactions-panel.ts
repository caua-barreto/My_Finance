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
import { BlocoAnalise } from '../../../ai/components/analysis-block/analysis-block';
import { ContextoFinanceiro, andamentoDoMes, resumirTransacoes } from '../../../ai/data/financial-context';
import { AdicionarTransacao } from '../add-transaction/add-transaction';
import { FiltrosTransacoes } from '../transaction-filters/transaction-filters';
import { GraficoCategorias } from '../category-chart/category-chart';
import { TabelaTransacoes } from '../transaction-table/transaction-table';
import { CODIGO_API, Filtros, TipoTransacao, Transacao } from '../../models/transaction.model';
import {
  categoriaDe,
  chaveMes,
  deslocarMes,
  estaNoPeriodo,
  formatarReais,
  nomeMes,
  somar,
  totaisPorCategoria,
} from '../../data/transaction-calculations';
import { TransacoesService } from '../../data/transactions.service';

type Estado = 'carregando' | 'pronto' | 'erro';

@Component({
  selector: 'app-painel-transacoes',
  imports: [FiltrosTransacoes, GraficoCategorias, TabelaTransacoes, BlocoAnalise, AdicionarTransacao],
  templateUrl: './transactions-panel.html',
  styleUrl: './transactions-panel.css',
})
export class PainelTransacoes {
  // ---------- Entradas (vêm da página) ----------
  readonly tipo = input.required<TipoTransacao>();
  readonly titulo = input.required<string>();
  /** Mostra o botão "+ Adicionar" (hoje só em Despesas). */
  readonly permiteAdicionar = input(false);

  private readonly service = inject(TransacoesService);

  // ---------- Estado ----------
  protected readonly estado = signal<Estado>('carregando');
  /** O que veio da API (ou dos dados de exemplo). */
  private readonly base = signal<Transacao[]>([]);
  /** Base + lançamentos criados nesta sessão. */
  private readonly todas = computed(() => this.service.juntar(this.base()));

  /** Mensagem curta de confirmação ("Despesa adicionada"). */
  protected readonly aviso = signal('');
  private temporizadorAviso?: ReturnType<typeof setTimeout>;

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

  /** Complemento do título, ex.: "em dez/26" ou "nos últimos 3 meses". */
  protected readonly descricaoPeriodo = computed(() => {
    const periodo = this.filtros().periodo;
    switch (periodo) {
      case 'tudo':
        return 'no total';
      case 'ultimos-3':
        return 'nos últimos 3 meses';
      case 'personalizado':
        return 'no período escolhido';
      default:
        return `em ${nomeMes(periodo)}`;
    }
  });

  /** Seção da IA correspondente a esta página. */
  protected readonly secao = computed(() => (this.tipo() === 'receita' ? 'receitas' : 'despesas'));

  /**
   * O que a IA analisa: o período filtrado (sem o filtro de categoria),
   * comparado ao mês anterior quando o período é um mês específico.
   */
  protected readonly contexto = computed<ContextoFinanceiro | null>(() => {
    if (this.estado() !== 'pronto') return null;
    const periodo = this.filtros().periodo;
    const ehMes = /^\d{4}-\d{2}$/.test(periodo);
    const anteriores = ehMes
      ? this.doTipo().filter((t) => t.date.startsWith(deslocarMes(periodo, -1)))
      : null;
    const resumo = resumirTransacoes(this.noPeriodo(), anteriores);

    const nomes: Record<string, string> = {
      tudo: 'todo o histórico',
      'ultimos-3': 'os últimos 3 meses',
      personalizado: 'o período escolhido',
    };
    const nome = ehMes ? nomeMes(periodo) : nomes[periodo];

    const base = { periodo: nome, mesEmAndamento: ehMes ? andamentoDoMes(periodo) : undefined };
    return this.tipo() === 'receita' ? { ...base, receitas: resumo } : { ...base, despesas: resumo };
  });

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
        this.base.set(lista);
        this.estado.set('pronto');
      },
      error: (erro) => {
        console.error('Falha ao buscar transações', erro);
        this.estado.set('erro');
      },
    });
  }

  /** Depois de adicionar: confirma e garante que o lançamento apareça no período. */
  protected aoAdicionar(transacao: Transacao): void {
    const mes = transacao.date.slice(0, 7);
    const { periodo } = this.filtros();
    if (/^\d{4}-\d{2}$/.test(periodo) && periodo !== mes) {
      this.filtros.update((f) => ({ ...f, periodo: mes }));
    }
    this.aviso.set(`${this.tipo() === 'despesa' ? 'Despesa adicionada' : 'Receita adicionada'}: ${transacao.description}`);
    clearTimeout(this.temporizadorAviso);
    this.temporizadorAviso = setTimeout(() => this.aviso.set(''), 4000);
  }

  protected aoImportar(quantidade: number): void {
    this.aviso.set(`${quantidade} ${quantidade === 1 ? 'lançamento importado' : 'lançamentos importados'} do extrato.`);
    clearTimeout(this.temporizadorAviso);
    this.temporizadorAviso = setTimeout(() => this.aviso.set(''), 4000);
  }

  /** Clique em uma categoria do gráfico: filtra por ela, ou limpa se já estava escolhida. */
  protected alternarCategoria(categoria: string): void {
    this.filtros.update((f) => ({
      ...f,
      categoria: f.categoria === categoria ? null : categoria,
    }));
  }
}
