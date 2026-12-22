import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_URL } from '../../../core/api.config';
import { Transaction } from '../models/transaction.model';
import { NewTransaction, TransactionsService } from './transactions.service';

describe('TransactionsService', () => {
  let service: TransactionsService;
  let http: HttpTestingController;

  const newTransaction: NewTransaction = {
    description: 'Ração',
    amount: 189.9,
    date: '2026-12-19T12:00:00',
    type: 2,
    category: 'Pets',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(TransactionsService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('grava no banco com POST e guarda a transação criada', () => {
    let created: Transaction | undefined;
    service.add(newTransaction).subscribe((t) => (created = t));

    const request = http.expectOne(`${API_URL}/transactions`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(newTransaction);
    request.flush({ ...newTransaction, id: 165 });

    expect(created?.id).toBe(165);
    expect(service.added().map((t) => t.id)).toEqual([165]);
  });

  it('junta as criadas na sessão sem repetir as que a lista já tem', () => {
    service.added.set([{ ...newTransaction, id: 165 }, { ...newTransaction, id: 166 }]);
    const base: Transaction[] = [{ ...newTransaction, id: 1 }, { ...newTransaction, id: 165 }];

    expect(service.merge(base).map((t) => t.id)).toEqual([1, 165, 166]);
  });
});
