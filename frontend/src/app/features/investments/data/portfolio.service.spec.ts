import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CarteiraService, ativoDaApi } from './portfolio.service';
import { API } from '../../../core/api.config';

const ITENS = [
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

describe('CarteiraService', () => {
  let service: CarteiraService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(CarteiraService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('busca a carteira na API e calcula os totais', () => {
    expect(service.carregando()).toBe(true);
    http.expectOne(`${API}/carteira`).flush(ITENS);

    expect(service.carregando()).toBe(false);
    expect(service.ativos().length).toBe(2);
    expect(service.patrimonio()).toBe(9069);
    expect(service.investido()).toBe(8000);
    expect(service.classes()[0].classe).toBe('Renda fixa');
    expect(service.ativos()[0].fonte).toBe('brapi');
  });

  it('mostra uma mensagem quando a API está fora do ar', () => {
    http.expectOne(`${API}/carteira`).error(new ProgressEvent('error'), { status: 0 });

    expect(service.carregando()).toBe(false);
    expect(service.erro()).toContain('backend');
    expect(service.ativos()).toEqual([]);
  });

  it('tentar de novo busca outra vez', () => {
    http.expectOne(`${API}/carteira`).error(new ProgressEvent('error'), { status: 500 });
    service.carregar();
    http.expectOne(`${API}/carteira`).flush(ITENS);
    expect(service.erro()).toBeNull();
    expect(service.ativos().length).toBe(2);
  });

  it('classe desconhecida vira Ações', () => {
    http.expectOne(`${API}/carteira`).flush([]);
    expect(ativoDaApi({ ...ITENS[0], classe: 'Cripto' }).classe).toBe('Ações');
  });
});
