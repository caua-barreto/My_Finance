import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_URL } from '../../../core/api.config';
import { toAsset } from './portfolio.mapper';
import { PortfolioService } from './portfolio.service';

const ITEMS = [
  {
    id: 1, nome: 'PETR4', ticker: 'PETR4', classe: 'Ações', quantidade: 100, precoMedio: 30,
    investido: 3000, precoAtual: 40.69, atual: 4069, rendimento: 35.63,
    fonte: 'brapi', horario: '2026-12-18T21:00:00+00:00', desatualizada: false,
  },
  {
    id: 2, nome: 'LCI BTG 2027', ticker: null, classe: 'Renda fixa', quantidade: 5, precoMedio: 1000,
    investido: 5000, precoAtual: null, atual: 5000, rendimento: 0,
    fonte: 'valor aplicado', horario: null, desatualizada: false,
  },
];

describe('PortfolioService', () => {
  let service: PortfolioService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(PortfolioService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('busca a carteira na API e calcula os totais', () => {
    expect(service.loading()).toBe(true);
    http.expectOne(`${API_URL}/carteira`).flush(ITEMS);

    expect(service.loading()).toBe(false);
    expect(service.assets().length).toBe(2);
    expect(service.netWorth()).toBe(9069);
    expect(service.invested()).toBe(8000);
    expect(service.classes()[0].assetClass).toBe('Renda fixa');
    expect(service.assets()[0].source).toBe('brapi');
  });

  it('mostra uma mensagem quando a API está fora do ar', () => {
    http.expectOne(`${API_URL}/carteira`).error(new ProgressEvent('error'), { status: 0 });

    expect(service.loading()).toBe(false);
    expect(service.error()).toContain('backend');
    expect(service.assets()).toEqual([]);
  });

  it('tentar de novo busca outra vez', () => {
    http.expectOne(`${API_URL}/carteira`).error(new ProgressEvent('error'), { status: 500 });
    service.load();
    http.expectOne(`${API_URL}/carteira`).flush(ITEMS);
    expect(service.error()).toBeNull();
    expect(service.assets().length).toBe(2);
  });

  it('classe desconhecida vira Ações', () => {
    http.expectOne(`${API_URL}/carteira`).flush([]);
    expect(toAsset({ ...ITEMS[0], classe: 'Cripto' }).assetClass).toBe('Ações');
  });
});
