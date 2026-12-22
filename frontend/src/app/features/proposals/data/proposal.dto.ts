import type { Transaction } from '../../transactions/models/transaction.model';
import type { ProposalAction, ProposalEntity, ProposalState } from '../models/proposal.model';

export interface TransactionDataDto {
  descricao?: string | null;
  valor?: number | null;
  data?: string | null;
  tipo?: number | null;
  categoria?: string | null;
}

export interface InvestmentDataDto {
  ticker?: string | null;
  quantidade?: number | null;
  precoMedio?: number | null;
  data?: string | null;
}

/** Exatamente como a API devolve e recebe. */
export interface ProposalDto {
  acao: ProposalAction;
  entidade: ProposalEntity;
  id?: number | null;
  transacao?: TransactionDataDto | null;
  investimento?: InvestmentDataDto | null;
  motivo?: string | null;
  duplicada?: boolean;
  origem?: string | null;
}

/** Cartão do chat como fica salvo no navegador, dentro da conversa. */
export interface ChatProposalDto extends ProposalDto {
  estado: ProposalState;
  erro?: string;
}

/** Resposta de POST /api/propostas/aplicar. */
export interface ApplyProposalsResultDto {
  transacoes: Transaction[];
  transacoesExcluidas: number[];
  investimentos: unknown[];
  investimentosExcluidos: number[];
}
