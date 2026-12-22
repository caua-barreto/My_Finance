// =====================================================================
// ANALYSIS BLOCK (bloco de análise)
//
// O QUE FAZ: o centro de cada aba. Um texto escrito pela IA sobre os dados
//            da aba, com uma conversa embutida logo abaixo.
// USADO POR: overview, transactions-panel, goals e investments
//
// Uso:  <app-analysis-block section="despesas" title="Análise das despesas"
//                          [context]="context()" />
//
// FLUXO DA ANÁLISE:
//   contexto pronto ─► já existe análise salva?
//        ├─ não ─► gera sozinho
//        └─ sim ─► os dados mudaram? ─► avisa e deixa o usuário decidir
//                                       (com IA real, cada análise custa)
//
// FLUXO DE UM CARTÃO DO CHAT:
//   pending ─► Confirmar ─► a API grava ─► confirmed
//      │                       └─ falhou ─► volta a pending, com o erro
//      └────► Descartar ─► discarded
//
// Conteúdo extra pode ser projetado abaixo do texto (<ng-content>).
// =====================================================================

import { DatePipe } from '@angular/common';
import { Component, ElementRef, computed, effect, inject, input, signal, untracked, viewChild } from '@angular/core';
import { apiErrorMessage, batchErrorMessage } from '../../../../core/api-error';
import { ProposalCard } from '../../../proposals/components/proposal-card/proposal-card';
import { ProposalsService } from '../../../proposals/data/proposals.service';
import { PROPOSAL_STATE } from '../../../proposals/models/proposal.model';
import { AnalystService } from '../../data/analyst.service';
import { contextKeyOf } from '../../data/financial-context.mapper';
import { isValidAnalysis, Section } from '../../models/analysis.model';
import { ChatMessage, MESSAGE_AUTHOR } from '../../models/chat.model';
import { FinancialContext } from '../../models/financial-context.model';
import { AiText } from '../ai-text/ai-text';

/** Perguntas prontas, mostradas enquanto a conversa está vazia. */
const SUGGESTED_QUESTIONS: Record<Section, string[]> = {
  resumo: ['Como foi meu mês?', 'Quanto preciso guardar por mês?', 'Como estão meus investimentos?'],
  receitas: ['De onde vem minha renda?', 'Minha renda está crescendo?'],
  despesas: ['Onde dá para cortar gastos?', 'Por que gastei mais este mês?'],
  metas: ['Quanto preciso guardar por mês?', 'Qual meta devo priorizar?'],
  investimentos: ['Como está dividida minha carteira?', 'Quanto está a Selic hoje?'],
};

@Component({
  selector: 'app-analysis-block',
  imports: [DatePipe, AiText, ProposalCard],
  templateUrl: './analysis-block.html',
  styleUrl: './analysis-block.css',
})
export class AnalysisBlock {
  private readonly analyst = inject(AnalystService);
  private readonly proposals = inject(ProposalsService);

  // ---------- Entradas ----------
  readonly section = input.required<Section>();
  readonly title = input.required<string>();
  /** null enquanto a página ainda carrega os dados. */
  readonly context = input<FinancialContext | null>(null);
  /** Versão maior, para o Resumo. */
  readonly highlighted = input(false);

  // ---------- Estado ----------
  protected readonly generating = signal(false);
  /** Mensagem do último erro ao gerar a análise ('' = sem erro). */
  protected readonly error = signal('');
  protected readonly answering = signal(false);
  /** Constante disponível no template. */
  protected readonly AUTHOR = MESSAGE_AUTHOR;
  protected readonly simulated = this.analyst.simulated;
  /** Cartões sendo gravados agora ("at|index"). Não é salvo: ao recarregar, volta a pendente. */
  protected readonly saving = signal<ReadonlySet<string>>(new Set());

  private readonly messageList = viewChild<ElementRef<HTMLElement>>('messageList');

  // ---------- Derivados ----------
  /** Análise salva desta seção; uma no formato antigo (sem tópicos) conta como inexistente. */
  private readonly saved = computed(() => {
    const saved = this.analyst.analyses()[this.section()];
    return saved && isValidAnalysis(saved.analysis) ? saved : undefined;
  });
  protected readonly analysis = computed(() => this.saved()?.analysis ?? null);

  /** Tópicos da análise ('**Rótulo:** frase'). */
  protected readonly topics = computed(() => this.analysis()?.topics ?? []);

  /** Os dados mudaram desde a última análise? */
  protected readonly outdated = computed(() => {
    const ctx = this.context();
    const saved = this.saved();
    return !!ctx && !!saved && saved.contextKey !== contextKeyOf(ctx);
  });

  protected readonly messages = computed(() => this.analyst.conversations()[this.section()] ?? []);
  protected readonly suggestedQuestions = computed(() => SUGGESTED_QUESTIONS[this.section()]);
  protected readonly titleId = computed(() => `analysis-${this.section()}`);

  constructor() {
    // Primeira análise: assim que houver contexto e nenhuma análise salva.
    effect(() => {
      const ctx = this.context();
      if (!ctx) return;
      untracked(() => {
        if (!this.saved() && !this.generating()) this.generate();
      });
    });
  }

  // ---------- Ações ----------

  protected generate(): void {
    const ctx = this.context();
    if (!ctx || this.generating()) return;

    this.generating.set(true);
    this.error.set('');
    this.analyst.analyze(this.section(), ctx).subscribe({
      next: (analysis) => {
        this.analyst.saveAnalysis(this.section(), analysis, ctx);
        this.generating.set(false);
      },
      error: (failure) => {
        this.error.set(apiErrorMessage(failure, 'Não foi possível gerar a análise.'));
        this.generating.set(false);
      },
    });
  }

  protected send(input: HTMLInputElement): void {
    this.ask(input.value);
    input.value = '';
  }

  protected ask(text: string): void {
    const question = text.trim();
    const ctx = this.context();
    if (!question || !ctx || this.answering()) return;

    const history = this.messages();
    this.analyst.addMessage(this.section(), MESSAGE_AUTHOR.user, question);
    this.answering.set(true);
    this.scrollToEnd();

    this.analyst.ask(this.section(), ctx, history, question).subscribe({
      next: (reply) => this.analyst.addMessage(this.section(), MESSAGE_AUTHOR.ai, reply.text, reply.proposals),
      error: (failure) => {
        this.analyst.addMessage(this.section(), MESSAGE_AUTHOR.ai, apiErrorMessage(failure, 'Não consegui responder agora. Tente de novo em instantes.'));
        this.answering.set(false);
        this.scrollToEnd();
      },
      complete: () => {
        this.answering.set(false);
        this.scrollToEnd();
      },
    });
  }

  // ---------- Cartões de proposta ----------

  protected proposalKey(m: ChatMessage, index: number): string {
    return `${m.at}|${index}`;
  }

  protected pendingCount(m: ChatMessage): number {
    return m.proposals?.filter((p) => p.state === PROPOSAL_STATE.pending).length ?? 0;
  }

  /** Confirma um cartão, ou todos os pendentes da mensagem (index = null). Um lote só: ou grava tudo, ou nada. */
  protected confirm(m: ChatMessage, index: number | null): void {
    const indexes = (m.proposals ?? [])
      .map((p, i) => ({ p, i }))
      .filter(({ p, i }) => p.state === PROPOSAL_STATE.pending && (index === null || i === index) && !this.saving().has(this.proposalKey(m, i)))
      .map(({ i }) => i);
    if (!indexes.length) return;

    const keys = indexes.map((i) => this.proposalKey(m, i));
    this.saving.update((s) => new Set([...s, ...keys]));
    const release = () => this.saving.update((s) => new Set([...s].filter((c) => !keys.includes(c))));
    const batch = indexes.map((i) => m.proposals![i]);

    this.proposals.apply(batch).subscribe({
      next: () => {
        release();
        for (const i of indexes) this.analyst.decideProposal(this.section(), m.at, i, { state: PROPOSAL_STATE.confirmed, error: undefined });
      },
      error: (failure) => {
        release();
        const error = batchErrorMessage(failure, 'Não foi possível salvar. Tente de novo.');
        for (const i of indexes) this.analyst.decideProposal(this.section(), m.at, i, { state: PROPOSAL_STATE.pending, error });
      },
    });
  }

  protected discard(m: ChatMessage, index: number): void {
    this.analyst.decideProposal(this.section(), m.at, index, { state: PROPOSAL_STATE.discarded, error: undefined });
  }

  protected clear(): void {
    this.analyst.clearConversation(this.section());
  }

  /** Mantém a última mensagem visível. */
  private scrollToEnd(): void {
    setTimeout(() => {
      const el = this.messageList()?.nativeElement;
      if (el) el.scrollTop = el.scrollHeight;
    });
  }
}
