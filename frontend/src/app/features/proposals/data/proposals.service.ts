// =====================================================================
// PROPOSALS SERVICE (serviço de propostas)
//
// O QUE FAZ: grava as mudanças que a pessoa confirmou.
// USADO POR: analysis-block (cartões do chat) e import-review (extrato)
//
// FLUXO:
//   propostas confirmadas ─► POST /api/propostas/aplicar
//        │  a API valida e grava tudo de uma vez (ou nada, se alguma
//        │  for inválida)
//        └─► TransactionsService.register  → telas de transações
//            PortfolioService.load         → carteira, se mudou
// =====================================================================

import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, delay, of, tap } from 'rxjs';
import { API_URL } from '../../../core/api.config';
import { USE_SAMPLE_TRANSACTIONS } from '../../../core/sample-mode';
import { PortfolioService } from '../../investments/data/portfolio.service';
import { TransactionsService } from '../../transactions/data/transactions.service';
import { PROPOSAL_ACTION, PROPOSAL_ENTITY, Proposal } from '../models/proposal.model';
import { ApplyProposalsResultDto } from './proposal.dto';
import { toProposalDto } from './proposal.mapper';

@Injectable({ providedIn: 'root' })
export class ProposalsService {
  private readonly http = inject(HttpClient);
  private readonly transactions = inject(TransactionsService);
  private readonly portfolio = inject(PortfolioService);

  /** Grava as propostas aceitas e atualiza as telas abertas. */
  apply(proposals: Proposal[]): Observable<ApplyProposalsResultDto> {
    const request = USE_SAMPLE_TRANSACTIONS
      ? of(simulateApply(proposals)).pipe(delay(300))
      : this.http.post<ApplyProposalsResultDto>(`${API_URL}/propostas/aplicar`, { propostas: proposals.map(toProposalDto) });
    return request.pipe(
      tap((result) => {
        this.transactions.register(result.transacoes, result.transacoesExcluidas);
        if (result.investimentos.length || result.investimentosExcluidos.length) this.portfolio.load();
      }),
    );
  }
}

/** Modo de exemplo (sem API): cria e exclui localmente. */
function simulateApply(proposals: Proposal[]): ApplyProposalsResultDto {
  const now = Date.now();
  const ofTransactions = proposals.filter((p) => p.entity === PROPOSAL_ENTITY.transaction);
  return {
    transacoes: ofTransactions
      .filter((p) => p.action === PROPOSAL_ACTION.create && p.transaction)
      .map((p, i) => ({
        id: -(now + i),
        description: p.transaction!.description ?? null,
        amount: p.transaction!.amount ?? 0,
        date: p.transaction!.date ?? new Date().toISOString(),
        type: p.transaction!.type ?? 2,
        category: p.transaction!.category ?? null,
      })),
    transacoesExcluidas: ofTransactions.filter((p) => p.action === PROPOSAL_ACTION.delete && p.id).map((p) => p.id!),
    investimentos: [],
    investimentosExcluidos: [],
  };
}
