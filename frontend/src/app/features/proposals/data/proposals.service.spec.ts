import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { batchErrorMessage } from '../../../core/api-error';
import { API_URL } from '../../../core/api.config';
import { TransactionsService } from '../../transactions/data/transactions.service';
import { Transaction } from '../../transactions/models/transaction.model';
import { Proposal } from '../models/proposal.model';
import { describeProposal } from './proposal-description';
import { ProposalsService } from './proposals.service';


const ifood: Transaction = { id: 7, description: 'iFood', amount: 45, date: '2026-12-18T12:00:00', type: 2, category: 'Alimentação fora' };
const groceries: Transaction = { id: 8, description: 'Mercado', amount: 300, date: '2026-12-10T12:00:00', type: 2, category: 'Mercado' };

describe('ProposalsService', () => {
  let service: ProposalsService;
  let transactions: TransactionsService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(ProposalsService);
    transactions = TestBed.inject(TransactionsService);
    http = TestBed.inject(HttpTestingController);
    http.match(`${API_URL}/carteira`).forEach((r) => r.flush([])); // carteira carrega ao iniciar
  });

  afterEach(() => http.verify());

  it('aplica as propostas e atualiza as telas: alteradas substituem, excluídas somem, novas entram', () => {
    const batch: Proposal[] = [{ action: 'alterar', entity: 'transacao', id: 7, transaction: { amount: 54 } }];
    service.apply(batch).subscribe();

    const request = http.expectOne(`${API_URL}/propostas/aplicar`);
    expect(request.request.body).toEqual({ propostas: [{ acao: 'alterar', entidade: 'transacao', id: 7, transacao: { valor: 54 } }] });
    const created: Transaction = { ...groceries, id: 9, description: 'Padaria', amount: 12 };
    request.flush({ transacoes: [{ ...ifood, amount: 54 }, created], transacoesExcluidas: [8], investimentos: [], investimentosExcluidos: [] });

    const list = transactions.merge([ifood, groceries]);
    expect(list.map((t) => [t.id, t.amount])).toEqual([[7, 54], [9, 12]]);
  });

  it('recarrega a carteira quando um investimento muda', () => {
    service.apply([{ action: 'excluir', entity: 'investimento', id: 3 }]).subscribe();
    http.expectOne(`${API_URL}/propostas/aplicar`).flush({ transacoes: [], transacoesExcluidas: [], investimentos: [], investimentosExcluidos: [3] });
    http.expectOne(`${API_URL}/carteira`).flush([]);
  });
});

/** O Intl separa "R$" do número com espaço não separável. */
const withSpaces = (d: { title: string; detail: string }) => ({ ...d, detail: d.detail.replace(/\s/g, ' ') });

describe('describeProposal e batchErrorMessage', () => {
  it('descreve criar, corrigir e excluir', () => {
    expect(withSpaces(describeProposal({ action: 'criar', entity: 'transacao', transaction: { description: 'iFood', amount: 45, date: '2026-12-18T00:00:00', type: 2, category: 'Alimentação fora' } })))
      .toEqual({ title: 'Adicionar despesa', detail: 'iFood · R$ 45,00 · 18/12/2026 · Alimentação fora' });
    expect(withSpaces(describeProposal({ action: 'alterar', entity: 'transacao', id: 7, transaction: { amount: 54 } })).detail).toBe('valor: R$ 54,00');
    expect(describeProposal({ action: 'excluir', entity: 'investimento', id: 3, investment: { ticker: 'PETR4', quantity: 100 } }))
      .toEqual({ title: 'Excluir investimento', detail: 'PETR4 · 100 cotas' });
  });

  it('usa a primeira mensagem de erro da API', () => {
    expect(batchErrorMessage({ status: 400, error: { erros: [{ indice: 0, mensagem: 'A data não pode ser futura.' }] } }, 'x')).toBe('A data não pode ser futura.');
    expect(batchErrorMessage({ status: 0 }, 'x')).toContain('API');
    expect(batchErrorMessage({ status: 500 }, 'padrão')).toBe('padrão');
  });
});
