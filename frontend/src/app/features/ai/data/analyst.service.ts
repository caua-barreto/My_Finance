// =====================================================================
// ANALISTA (serviço de IA)
//
// Único ponto de contato do frontend com a IA. Todas as abas pedem
// análises e respostas por aqui. Hoje responde com a IA simulada;
// para usar um modelo de verdade, desligue USAR_IA_SIMULADA e crie no
// backend as duas rotas abaixo.
//
// Contrato esperado da API:
//   POST /api/ia/analise   { secao, contexto }                       → Analise
//   POST /api/ia/conversa  { secao, contexto, historico, pergunta }  → { texto }
//
// "contexto" é o ContextoFinanceiro (ia/contexto.ts). Ele leva dados
// financeiros do usuário para o modelo: o backend deve tratá-lo como
// dado sensível (sem logs, sem guardar além do necessário).
// =====================================================================

import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, delay, map, of } from 'rxjs';
import { signalPersistido } from '../../../core/persisted-signal';
import { USAR_IA_SIMULADA } from '../../../core/sample-mode';
import { ContextoFinanceiro } from './financial-context';
import type { Proposta } from '../../proposals/data/proposals.service';
import { Analise, Mensagem, PropostaNoChat, RespostaDaConversa, Secao } from '../models/ai.model';
import { analisarSimulado, conversarSimulado } from './simulated-ai';
import { API } from '../../../core/api.config';

const ROTA_IA = `${API}/ia`;

/** Análise guardada junto com a "assinatura" dos dados que a geraram. */
export interface AnaliseSalva {
  analise: Analise;
  chave: string;
}

/** Assinatura do contexto: muda sempre que algum dado analisado muda. */
export function chaveDoContexto(contexto: ContextoFinanceiro): string {
  return JSON.stringify(contexto);
}

@Injectable({ providedIn: 'root' })
export class AnalistaService {
  private readonly http = inject(HttpClient);

  readonly simulada = USAR_IA_SIMULADA;

  /** Última análise de cada seção, para não gerar de novo a cada visita. */
  readonly analises = signalPersistido<Partial<Record<Secao, AnaliseSalva>>>('analises', {});

  /** Conversa de cada seção. */
  readonly conversas = signalPersistido<Partial<Record<Secao, Mensagem[]>>>('conversas', {});

  // ---------- Chamadas à IA ----------

  analisar(secao: Secao, contexto: ContextoFinanceiro): Observable<Analise> {
    if (this.simulada) return of(analisarSimulado(secao, contexto)).pipe(delay(1100));
    return this.http.post<Analise>(`${ROTA_IA}/analise`, { secao, contexto });
  }

  /** Resposta do chat. Pode trazer propostas de mudança (cartões para confirmar). */
  perguntar(secao: Secao, contexto: ContextoFinanceiro, historico: Mensagem[], pergunta: string): Observable<RespostaDaConversa> {
    if (this.simulada) return of(conversarSimulado(contexto, pergunta)).pipe(delay(800));
    // Só autor e texto vão para o modelo; os cartões ficam no navegador.
    const enviado = historico.map(({ autor, texto, em }) => ({ autor, texto, em }));
    return this.http
      .post<Partial<RespostaDaConversa>>(`${ROTA_IA}/conversa`, { secao, contexto, historico: enviado, pergunta })
      .pipe(map((r) => ({ texto: r.texto ?? '', propostas: r.propostas ?? [] })));
  }

  // ---------- Estado salvo ----------

  salvarAnalise(secao: Secao, analise: Analise, contexto: ContextoFinanceiro): void {
    this.analises.update((todas) => ({ ...todas, [secao]: { analise, chave: chaveDoContexto(contexto) } }));
  }

  adicionarMensagem(secao: Secao, autor: Mensagem['autor'], texto: string, propostas: Proposta[] = []): void {
    const mensagem: Mensagem = { autor, texto, em: new Date().toISOString() };
    if (propostas.length) mensagem.propostas = propostas.map((p) => ({ ...p, estado: 'pendente' as const }));
    this.conversas.update((todas) => ({ ...todas, [secao]: [...(todas[secao] ?? []), mensagem] }));
  }

  /** Registra o que a pessoa decidiu sobre um cartão (fica salvo com a conversa). */
  decidirProposta(secao: Secao, em: string, indice: number, mudanca: Pick<PropostaNoChat, 'estado'> & { erro?: string }): void {
    this.conversas.update((todas) => ({
      ...todas,
      [secao]: (todas[secao] ?? []).map((m) =>
        m.em !== em || !m.propostas
          ? m
          : { ...m, propostas: m.propostas.map((p, i) => (i === indice ? { ...p, ...mudanca } : p)) },
      ),
    }));
  }

  limparConversa(secao: Secao): void {
    this.conversas.update((todas) => ({ ...todas, [secao]: [] }));
  }
}
