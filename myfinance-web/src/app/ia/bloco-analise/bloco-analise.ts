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
import { Secao, analiseValida } from '../ia.model';
import { TextoIa } from '../texto-ia/texto-ia';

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
  imports: [DatePipe, TextoIa],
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
  /** Mensagem do último erro ao gerar a análise ('' = sem erro). */
  protected readonly erro = signal('');
  protected readonly respondendo = signal(false);
  protected readonly simulada = this.analista.simulada;

  private readonly lista = viewChild<ElementRef<HTMLElement>>('lista');

  // ---------- Derivados ----------
  /** Análise salva desta seção; uma no formato antigo (sem tópicos) conta como inexistente. */
  private readonly salva = computed(() => {
    const salva = this.analista.analises()[this.secao()];
    return salva && analiseValida(salva.analise) ? salva : undefined;
  });
  protected readonly analise = computed(() => this.salva()?.analise ?? null);

  /** Tópicos da análise ('**Rótulo:** frase'). */
  protected readonly topicos = computed(() => this.analise()?.topicos ?? []);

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
    this.erro.set('');
    this.analista.analisar(this.secao(), ctx).subscribe({
      next: (analise) => {
        this.analista.salvarAnalise(this.secao(), analise, ctx);
        this.gerando.set(false);
      },
      error: (falha) => {
        this.erro.set(mensagemDeErro(falha, 'Não foi possível gerar a análise.'));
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
      error: (falha) => {
        this.analista.adicionarMensagem(this.secao(), 'ia', mensagemDeErro(falha, 'Não consegui responder agora. Tente de novo em instantes.'));
        this.respondendo.set(false);
        this.rolarParaFim();
      },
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

/**
 * Texto para mostrar quando a chamada à IA falha.
 * A API manda { mensagem } pronta (ex.: "A IA não está configurada no servidor").
 * Status 0 = a API nem respondeu.
 */
function mensagemDeErro(falha: unknown, padrao: string): string {
  const resposta = falha as { status?: number; error?: { mensagem?: unknown } } | null;
  if (resposta?.status === 0) return 'Não foi possível falar com a API. Verifique se ela está rodando.';
  const mensagem = resposta?.error?.mensagem;
  return typeof mensagem === 'string' && mensagem ? mensagem : padrao;
}
