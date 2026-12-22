// =====================================================================
// PROPOSAL MODEL (modelo de proposta)
//
// Uma proposta é uma mudança sugerida pela IA (chat) ou pela importação.
// Nada é gravado até a pessoa confirmar.
//
// LEGENDA:
//   action = o que fazer (criar, alterar, excluir)
//   entity = em quê (transação ou investimento)
//   state  = o que a pessoa decidiu sobre o cartão, no chat
//
// Os VALORES ficam em português de propósito: são os que a API troca e os
// que já estão salvos nas conversas. No código, use as constantes.
// =====================================================================

export const PROPOSAL_ACTION = { create: 'criar', update: 'alterar', delete: 'excluir' } as const;
export type ProposalAction = (typeof PROPOSAL_ACTION)[keyof typeof PROPOSAL_ACTION];

export const PROPOSAL_ENTITY = { transaction: 'transacao', investment: 'investimento' } as const;
export type ProposalEntity = (typeof PROPOSAL_ENTITY)[keyof typeof PROPOSAL_ENTITY];

export const PROPOSAL_STATE = { pending: 'pendente', confirmed: 'confirmada', discarded: 'descartada' } as const;
export type ProposalState = (typeof PROPOSAL_STATE)[keyof typeof PROPOSAL_STATE];

export interface TransactionData {
  description?: string | null;
  amount?: number | null;
  date?: string | null; // ISO
  type?: number | null; // 1 = receita, 2 = despesa
  category?: string | null;
}

export interface InvestmentData {
  ticker?: string | null;
  quantity?: number | null;
  averagePrice?: number | null;
  date?: string | null;
}

export interface Proposal {
  action: ProposalAction;
  entity: ProposalEntity;
  id?: number | null;
  transaction?: TransactionData | null;
  investment?: InvestmentData | null;
  reason?: string | null;
  isDuplicate?: boolean;
  source?: string | null;
}

/** Proposta do chat com o que a pessoa decidiu (salva junto da conversa). */
export interface ChatProposal extends Proposal {
  state: ProposalState;
  error?: string;
}
