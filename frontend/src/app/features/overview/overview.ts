// =====================================================================
// RESUMO (aba principal)
//
// Indicadores no topo, a análise da IA sobre o mês inteiro (receitas,
// despesas, metas e investimentos) e os insights curtos que ela destacou.
// =====================================================================

import { Component, computed, inject, signal } from '@angular/core';
import { CarteiraService } from '../investments/data/portfolio.service';
import { IndicadoresService } from '../indicators/data/indicators.service';
import { MetasService } from '../goals/data/goals.service';
import { AnalistaService } from '../ai/data/analyst.service';
import { BlocoAnalise } from '../ai/components/analysis-block/analysis-block';
import { TextoIa } from '../ai/components/ai-text/ai-text';
import {
  ContextoFinanceiro,
  andamentoDoMes,
  carteiraNoContexto,
  doMes,
  mediasMensais,
  metasNoContexto,
  resumirTransacoes,
} from '../ai/data/financial-context';
import { Transacao } from '../transactions/models/transaction.model';
import { chaveMes, deslocarMes, nomeMes } from '../transactions/data/transaction-calculations';
import { TransacoesService } from '../transactions/data/transactions.service';

@Component({
  imports: [BlocoAnalise, TextoIa],
  selector: 'app-relatorio',
  styleUrl: './overview.css',
  templateUrl: './overview.html',
})
export class Relatorio {
  private readonly transacoes = inject(TransacoesService);
  private readonly metas = inject(MetasService);
  private readonly carteira = inject(CarteiraService);
  private readonly analista = inject(AnalistaService);
  private readonly servicoDeIndicadores = inject(IndicadoresService);
  protected readonly indicadores = this.servicoDeIndicadores.valores;

  private readonly hoje = new Date();
  private readonly mes = chaveMes(this.hoje);
  protected readonly dataDeHoje = this.hoje.toLocaleDateString('pt-BR', { day: 'numeric', month: 'long' });

  private readonly base = signal<Transacao[] | null>(null);
  protected readonly estado = signal<'carregando' | 'pronto' | 'erro'>('carregando');
  private readonly todas = computed(() => {
    const base = this.base();
    return base ? this.transacoes.juntar(base) : null;
  });

  /**
   * Tudo o que a IA precisa para falar do mês. Fica null (nada vai para a IA)
   * até as três fontes responderem: transações, carteira e indicadores.
   * Se a carteira falhar, ela sai do contexto em vez de ir zerada.
   */
  protected readonly contexto = computed<ContextoFinanceiro | null>(() => {
    const todas = this.todas();
    if (!todas || this.carteira.carregando() || !this.servicoDeIndicadores.pronto()) return null;

    const anterior = deslocarMes(this.mes, -1);
    const medias = mediasMensais(todas, this.mes);
    const c = this.carteira;

    return {
      periodo: nomeMes(this.mes),
      mesEmAndamento: andamentoDoMes(this.mes, this.hoje),
      receitas: resumirTransacoes(doMes(todas, this.mes, 'receita'), doMes(todas, anterior, 'receita')),
      despesas: resumirTransacoes(doMes(todas, this.mes, 'despesa'), doMes(todas, anterior, 'despesa')),
      sobraMediaMensal: medias.sobra,
      despesaMediaMensal: medias.despesa,
      metas: metasNoContexto(this.metas.metas()),
      perfil: this.metas.perfil(),
      carteira: c.erro() ? undefined : carteiraNoContexto(c.ativos(), c.classes(), c.patrimonio(), c.investido(), c.rentabilidade()),
      indicadores: this.indicadores(),
    };
  });

  /** Insights da última análise do Resumo. */
  protected readonly insights = computed(() => this.analista.analises().resumo?.analise.insights ?? []);

  constructor() {
    this.carregar();
  }

  /**
   * Busca as transações (também usado pelo "Tentar de novo"). Uma falha vira
   * estado de erro: antes virava lista vazia e a IA analisava R$ 0,00.
   */
  protected carregar(): void {
    this.estado.set('carregando');
    this.transacoes.listar().subscribe({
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

  /** Número com duas casas no padrão brasileiro; '—' quando o indicador não veio. */
  protected decimal(valor: number | null): string {
    return valor === null ? '—' : valor.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }
}
