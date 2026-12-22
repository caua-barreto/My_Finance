// =====================================================================
// PROPOSAL MAPPER (conversão de propostas)
//
// Converte entre os campos da API (português) e o modelo (inglês).
//
// Os dois lados diferenciam null de "não informado" (undefined): null vai
// no JSON, undefined não. Por isso a conversão só repassa o que recebeu.
// =====================================================================

import { ChatProposal, InvestmentData, Proposal, TransactionData } from '../models/proposal.model';
import { ChatProposalDto, InvestmentDataDto, ProposalDto, TransactionDataDto } from './proposal.dto';

// ---------- API → modelo ----------

function toTransactionData(dto: TransactionDataDto): TransactionData {
  return { description: dto.descricao, amount: dto.valor, date: dto.data, type: dto.tipo, category: dto.categoria };
}

function toInvestmentData(dto: InvestmentDataDto): InvestmentData {
  return { ticker: dto.ticker, quantity: dto.quantidade, averagePrice: dto.precoMedio, date: dto.data };
}

export function toProposal(dto: ProposalDto): Proposal {
  return {
    action: dto.acao,
    entity: dto.entidade,
    id: dto.id,
    transaction: dto.transacao && toTransactionData(dto.transacao),
    investment: dto.investimento && toInvestmentData(dto.investimento),
    reason: dto.motivo,
    isDuplicate: dto.duplicada,
    source: dto.origem,
  };
}

export function toChatProposal(dto: ChatProposalDto): ChatProposal {
  return { ...toProposal(dto), state: dto.estado, error: dto.erro };
}

// ---------- modelo → API ----------

function toTransactionDataDto(data: TransactionData): TransactionDataDto {
  return { descricao: data.description, valor: data.amount, data: data.date, tipo: data.type, categoria: data.category };
}

function toInvestmentDataDto(data: InvestmentData): InvestmentDataDto {
  return { ticker: data.ticker, quantidade: data.quantity, precoMedio: data.averagePrice, data: data.date };
}

/** Só o que a API conhece: o estado e o erro do cartão ficam no navegador. */
export function toProposalDto(proposal: Proposal): ProposalDto {
  return {
    acao: proposal.action,
    entidade: proposal.entity,
    id: proposal.id,
    transacao: proposal.transaction && toTransactionDataDto(proposal.transaction),
    investimento: proposal.investment && toInvestmentDataDto(proposal.investment),
    motivo: proposal.reason,
    duplicada: proposal.isDuplicate,
    origem: proposal.source,
  };
}

export function toChatProposalDto(proposal: ChatProposal): ChatProposalDto {
  return { ...toProposalDto(proposal), estado: proposal.state, erro: proposal.error };
}
