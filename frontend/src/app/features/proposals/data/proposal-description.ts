// =====================================================================
// PROPOSAL DESCRIPTION (texto da proposta)
//
// Monta o título e a linha de detalhe que aparecem no cartão.
// Ex.: "Adicionar despesa" / "iFood · R$ 45,00 · 18/12/2026 · Alimentação"
// =====================================================================

import { formatCurrency } from '../../../shared/currency.utils';
import { formatDate } from '../../../shared/date.utils';
import { PROPOSAL_ACTION, PROPOSAL_ENTITY, Proposal } from '../models/proposal.model';

export interface ProposalDescription {
  title: string;
  detail: string;
}

const joinParts = (parts: (string | null | undefined)[]) => parts.filter(Boolean).join(' · ');

export function describeProposal(proposal: Proposal): ProposalDescription {
  return proposal.entity === PROPOSAL_ENTITY.investment ? describeInvestment(proposal) : describeTransaction(proposal);
}

function describeInvestment({ action, investment }: Proposal): ProposalDescription {
  const data = investment ?? {};
  const title = {
    [PROPOSAL_ACTION.create]: 'Adicionar investimento',
    [PROPOSAL_ACTION.update]: 'Corrigir investimento',
    [PROPOSAL_ACTION.delete]: 'Excluir investimento',
  }[action];
  const detail = joinParts([
    data.ticker,
    data.quantity != null ? `${data.quantity} ${data.quantity === 1 ? 'cota' : 'cotas'}` : null,
    data.averagePrice != null ? `preço médio ${formatCurrency(data.averagePrice)}` : null,
    data.date && action !== PROPOSAL_ACTION.delete ? formatDate(data.date) : null,
  ]);
  return { title, detail };
}

function describeTransaction({ action, transaction }: Proposal): ProposalDescription {
  const data = transaction ?? {};
  const kind = data.type === 1 ? 'receita' : 'despesa';
  const title = {
    [PROPOSAL_ACTION.create]: `Adicionar ${kind}`,
    [PROPOSAL_ACTION.update]: 'Corrigir lançamento',
    [PROPOSAL_ACTION.delete]: 'Excluir lançamento',
  }[action];

  // Numa correção só vêm os campos que mudam, então cada um leva o seu nome.
  const isUpdate = action === PROPOSAL_ACTION.update;
  const label = (name: string, value: string) => (isUpdate ? `${name}: ${value}` : value);
  const detail = joinParts([
    data.description ? label('descrição', data.description) : null,
    data.amount != null ? label('valor', formatCurrency(data.amount)) : null,
    data.date ? label('data', formatDate(data.date)) : null,
    data.category ? label('categoria', data.category) : null,
    isUpdate && data.type ? `tipo: ${kind}` : null,
  ]);
  return { title, detail };
}
