import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Transacao } from '../models/transaction.model';
import { NovaTransacao, TransacoesService } from './transactions.service';
import { API } from '../../../core/api.config';

describe('TransacoesService', () => {
  let service: TransacoesService;
  let http: HttpTestingController;

  const nova: NovaTransacao = {
    description: 'Ração',
    amount: 189.9,
    date: '2026-12-19T12:00:00',
    type: 2,
    category: 'Pets',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(TransacoesService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('grava no banco com POST e guarda a transação criada', () => {
    let criada: Transacao | undefined;
    service.adicionar(nova).subscribe((t) => (criada = t));

    const pedido = http.expectOne(`${API}/transactions`);
    expect(pedido.request.method).toBe('POST');
    expect(pedido.request.body).toEqual(nova);
    pedido.flush({ ...nova, id: 165 });

    expect(criada?.id).toBe(165);
    expect(service.novas().map((t) => t.id)).toEqual([165]);
  });

  it('junta as criadas na sessão sem repetir as que a lista já tem', () => {
    service.novas.set([{ ...nova, id: 165 }, { ...nova, id: 166 }]);
    const base: Transacao[] = [{ ...nova, id: 1 }, { ...nova, id: 165 }];

    expect(service.juntar(base).map((t) => t.id)).toEqual([1, 165, 166]);
  });
});
