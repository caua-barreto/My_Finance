// =====================================================================
// ANALYST SERVICE (analista: serviço de IA)
//
// O QUE FAZ: único ponto de contato do frontend com a IA. Todas as abas
//            pedem análises e respostas por aqui.
// USADO POR: analysis-block, overview (insights) e goals (sugestões)
//
// ROTAS DA API:
//   POST /api/ia/analise   { secao, contexto }                       → análise
//   POST /api/ia/conversa  { secao, contexto, historico, pergunta }  → { texto, propostas }
//
// O "contexto" leva dados financeiros do usuário para o modelo: o backend
// deve tratá-lo como dado sensível (sem logs, sem guardar além do
// necessário).
//
// Com USE_SIMULATED_AI ligado, responde com a IA simulada (simulated-ai.ts).
//
// LEGENDA:
//   analyses      = última análise de cada aba, salva no navegador
//   conversations = conversa de cada aba, salva no navegador
// =====================================================================

import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, delay, map, of } from 'rxjs';
import { API_URL } from '../../../core/api.config';
import { persistedSignal } from '../../../core/persisted-signal';
import { USE_SIMULATED_AI } from '../../../core/sample-mode';
import { ChatProposal, PROPOSAL_STATE, Proposal } from '../../proposals/models/proposal.model';
import { FinancialAnalysis, Section } from '../models/analysis.model';
import { ChatMessage, ChatReply, MessageAuthor } from '../models/chat.model';
import { FinancialContext } from '../models/financial-context.model';
import { FinancialAnalysisDto } from './analysis.dto';
import { SavedAnalyses, savedAnalysesCodec, toAnalysis } from './analysis.mapper';
import { ChatReplyDto } from './chat.dto';
import { Conversations, conversationsCodec, toChatReply, toHistoryItemDto } from './chat.mapper';
import { contextKeyOf, toFinancialContextDto } from './financial-context.mapper';
import { simulateAnalysis, simulateChat } from './simulated-ai';

const AI_URL = `${API_URL}/ia`;

@Injectable({ providedIn: 'root' })
export class AnalystService {
  private readonly http = inject(HttpClient);

  readonly simulated = USE_SIMULATED_AI;

  /** Última análise de cada seção, para não gerar de novo a cada visita. */
  readonly analyses = persistedSignal<SavedAnalyses>('analises', {}, savedAnalysesCodec);

  /** Conversa de cada seção. */
  readonly conversations = persistedSignal<Conversations>('conversas', {}, conversationsCodec);

  // ---------- Chamadas à IA ----------

  analyze(section: Section, context: FinancialContext): Observable<FinancialAnalysis> {
    if (this.simulated) return of(simulateAnalysis(section, context)).pipe(delay(1100));
    return this.http
      .post<FinancialAnalysisDto>(`${AI_URL}/analise`, { secao: section, contexto: toFinancialContextDto(context) })
      .pipe(map(toAnalysis));
  }

  /** Resposta do chat. Pode trazer propostas de mudança (cartões para confirmar). */
  ask(section: Section, context: FinancialContext, history: ChatMessage[], question: string): Observable<ChatReply> {
    if (this.simulated) return of(simulateChat(context, question)).pipe(delay(800));
    return this.http
      .post<ChatReplyDto>(`${AI_URL}/conversa`, {
        secao: section,
        contexto: toFinancialContextDto(context),
        historico: history.map(toHistoryItemDto),
        pergunta: question,
      })
      .pipe(map(toChatReply));
  }

  // ---------- Estado salvo ----------

  saveAnalysis(section: Section, analysis: FinancialAnalysis, context: FinancialContext): void {
    this.analyses.update((all) => ({ ...all, [section]: { analysis, contextKey: contextKeyOf(context) } }));
  }

  addMessage(section: Section, author: MessageAuthor, text: string, proposals: Proposal[] = []): void {
    const message: ChatMessage = { author, text, at: new Date().toISOString() };
    if (proposals.length) message.proposals = proposals.map((p) => ({ ...p, state: PROPOSAL_STATE.pending }));
    this.conversations.update((all) => ({ ...all, [section]: [...(all[section] ?? []), message] }));
  }

  /** Registra o que a pessoa decidiu sobre um cartão (fica salvo com a conversa). */
  decideProposal(section: Section, at: string, index: number, change: Pick<ChatProposal, 'state'> & { error?: string }): void {
    this.conversations.update((all) => ({
      ...all,
      [section]: (all[section] ?? []).map((m) =>
        m.at !== at || !m.proposals
          ? m
          : { ...m, proposals: m.proposals.map((p, i) => (i === index ? { ...p, ...change } : p)) },
      ),
    }));
  }

  clearConversation(section: Section): void {
    this.conversations.update((all) => ({ ...all, [section]: [] }));
  }
}
