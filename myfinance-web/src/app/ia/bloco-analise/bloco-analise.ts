// =====================================================================
// BLOCO DE ANÁLISE
//
// O centro de cada aba: um texto escrito pela IA sobre os dados da aba,
// com uma conversa embutida logo abaixo.
//
// Uso:  <app-bloco-analise secao="despesas" titulo="Análise das despesas"
//                          [contexto]="contexto()" />
//
// - Gera a análise sozinho na primeira vez que o contexto fica pronto.
// - Depois disso, se os dados mudarem, NÃO gera de novo sozinho: mostra
//   "Os dados mudaram" e deixa o usuário decidir (com IA real, cada
//   análise custa).
// - Conteúdo extra pode ser projetado abaixo do texto (<ng-content>).
// =====================================================================

import { DatePipe } from '@angular/common';
import { Component, ElementRef, computed, effect, inject, input, signal, untracked, viewChild } from '@angular/core';
import { AnalistaService, chaveDoContexto } from '../analista.service';
import { ContextoFinanceiro } from '../contexto';
import { Secao, segmentar } from '../ia.model';

/** Perguntas prontas, mostradas enquanto a conversa está vazia. */
const PERGUNTAS: Record<Secao, string[]> = {
  resumo: ['Como foi meu mês?', 'Quanto preciso guardar por mês?', 'Como estão meus investimentos?'],
  receitas: ['De onde vem minha renda?', 'Minha renda está crescendo?'],
  despesas: ['Onde dá para cortar gastos?', 'Por que gastei mais este mês?'],
  metas: ['Quanto preciso guardar por mês?', 'Qual meta devo priorizar?'],
  investimentos: ['Como está dividida minha carteira?', 'Quanto está a Selic hoje?'],
};

@Component({
  selector: 'app-bloco-analise',
  imports: [DatePipe],
  templateUrl: './bloco-analise.html',
  styleUrl: './bloco-analise.css',
})
export class BlocoAnalise {
  private readonly analista = inject(AnalistaService);

  // ---------- Entradas ----------
  readonly secao = input.required<Secao>();
  readonly titulo = input.required<string>();
  /** null enquanto a página ainda carrega os dados. */
  readonly contexto = input<ContextoFinanceiro | null>(null);
  /** Versão maior, para o Resumo. */
  readonly destaque = input(false);

  // ---------- Estado ----------
  protected readonly gerando = signal(false);
  protected readonly erro = signal(false);
  protected readonly respondendo = signal(false);
  protected readonly simulada = this.analista.simulada;

  private readonly lista = viewChild<ElementRef<HTMLElement>>('lista');

  // ---------- Derivados ----------
  private readonly salva = computed(() => this.analista.analises()[this.secao()]);
  protected readonly analise = computed(() => this.salva()?.analise ?? null);

  /** Parágrafos já divididos em trechos normais e em negrito. */
  protected readonly paragrafos = computed(() => this.analise()?.paragrafos.map(segmentar) ?? []);

  /** Os dados mudaram desde a última análise? */
  protected readonly desatualizada = computed(() => {
    const ctx = this.contexto();
    const salva = this.salva();
    return !!ctx && !!salva && salva.chave !== chaveDoContexto(ctx);
  });

  protected readonly mensagens = computed(() => this.analista.conversas()[this.secao()] ?? []);
  protected readonly perguntasProntas = computed(() => PERGUNTAS[this.secao()]);
  protected readonly idTitulo = computed(() => `analise-${this.secao()}`);

  constructor() {
    // Primeira análise: assim que houver contexto e nenhuma análise salva.
    effect(() => {
      const ctx = this.contexto();
      if (!ctx) return;
      untracked(() => {
        if (!this.salva() && !this.gerando()) this.gerar();
      });
    });
  }

  // ---------- Ações ----------

  protected gerar(): void {
    const ctx = this.contexto();
    if (!ctx || this.gerando()) return;

    this.gerando.set(true);
    this.erro.set(false);
    this.analista.analisar(this.secao(), ctx).subscribe({
      next: (analise) => {
        this.analista.salvarAnalise(this.secao(), analise, ctx);
        this.gerando.set(false);
      },
      error: (falha) => {
        console.error('Falha ao gerar análise', falha);
        this.erro.set(true);
        this.gerando.set(false);
      },
    });
  }

  protected enviar(campo: HTMLInputElement): void {
    this.perguntar(campo.value);
    campo.value = '';
  }

  protected perguntar(texto: string): void {
    const pergunta = texto.trim();
    const ctx = this.contexto();
    if (!pergunta || !ctx || this.respondendo()) return;

    const historico = this.mensagens();
    this.analista.adicionarMensagem(this.secao(), 'voce', pergunta);
    this.respondendo.set(true);
    this.rolarParaFim();

    this.analista.perguntar(this.secao(), ctx, historico, pergunta).subscribe({
      next: (resposta) => this.analista.adicionarMensagem(this.secao(), 'ia', resposta),
      error: () =>
        this.analista.adicionarMensagem(this.secao(), 'ia', 'Não consegui responder agora. Tente de novo em instantes.'),
      complete: () => {
        this.respondendo.set(false);
        this.rolarParaFim();
      },
    });
  }

  protected limpar(): void {
    this.analista.limparConversa(this.secao());
  }

  /** Mantém a última mensagem visível. */
  private rolarParaFim(): void {
    setTimeout(() => {
      const el = this.lista()?.nativeElement;
      if (el) el.scrollTop = el.scrollHeight;
    });
  }
}
