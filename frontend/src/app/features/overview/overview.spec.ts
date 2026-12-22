import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { API_URL } from '../../core/api.config';
import { Overview } from './overview';

const TRANSACTIONS = [
  { id: 1, description: 'Salário', amount: 8000, date: '2026-12-05T12:00:00', type: 1, category: 'Salário' },
  { id: 2, description: 'Mercado', amount: 600, date: '2026-12-06T12:00:00', type: 2, category: 'Alimentação' },
];
const PORTFOLIO = [
  {
    id: 1, nome: 'PETR4', ticker: 'PETR4', classe: 'Ações', quantidade: 100, precoMedio: 30,
    investido: 3000, precoAtual: 40.69, atual: 4069, rendimento: 35.63,
    fonte: 'brapi', horario: '2026-12-18T21:00:00+00:00', desatualizada: false,
  },
];
const INDICATORS = { dolar: 5.42, selic: 14.25, ipca: 4.82, igpm: null };

// D1: o Resumo espera transações, carteira e indicadores antes de chamar a IA.
describe('Overview (Resumo)', () => {
  let fixture: ComponentFixture<Overview>;
  let http: HttpTestingController;
  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [Overview],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Overview);
    await fixture.whenStable();
  });

  afterEach(() => localStorage.clear());

  it('espera a carteira antes de pedir a análise, e pede uma vez só', async () => {
    http.expectOne(`${API_URL}/transactions`).flush(TRANSACTIONS);
    http.expectOne(`${API_URL}/indicadores`).flush(INDICATORS);
    await fixture.whenStable();
    http.expectNone(`${API_URL}/ia/analise`); // a carteira (brapi/Yahoo) ainda não respondeu

    http.expectOne(`${API_URL}/carteira`).flush(PORTFOLIO);
    await fixture.whenStable();
    const request = http.expectOne(`${API_URL}/ia/analise`);
    expect(request.request.body.contexto.carteira.patrimonio).toBe(4069);
    http.expectNone(`${API_URL}/ia/analise`);
  });

  it('falha nas transações vira aviso, e nada vai para a IA', async () => {
    http.expectOne(`${API_URL}/transactions`).flush({}, { status: 500, statusText: 'Erro' });
    http.expectOne(`${API_URL}/indicadores`).flush(INDICATORS);
    http.expectOne(`${API_URL}/carteira`).flush(PORTFOLIO);
    await fixture.whenStable();

    http.expectNone(`${API_URL}/ia/analise`);
    expect(text()).toContain('Não foi possível carregar as transações');
  });

  it('carteira com falha sai do contexto em vez de ir zerada', async () => {
    http.expectOne(`${API_URL}/transactions`).flush(TRANSACTIONS);
    http.expectOne(`${API_URL}/indicadores`).flush(INDICATORS);
    http.expectOne(`${API_URL}/carteira`).flush({}, { status: 500, statusText: 'Erro' });
    await fixture.whenStable();

    const request = http.expectOne(`${API_URL}/ia/analise`);
    expect(request.request.body.contexto.carteira).toBeUndefined();
  });

  it('mostra IPCA e IGP-M como 12 meses e "—" no que não veio', async () => {
    http.expectOne(`${API_URL}/transactions`).flush(TRANSACTIONS);
    http.expectOne(`${API_URL}/indicadores`).flush(INDICATORS);
    http.expectOne(`${API_URL}/carteira`).flush(PORTFOLIO);
    await fixture.whenStable();
    http.match(`${API_URL}/ia/analise`);

    expect(text()).toContain('IPCA 12m');
    expect(text()).toContain('IGP-M 12m');
    expect(text()).toContain('—');
  });
});
