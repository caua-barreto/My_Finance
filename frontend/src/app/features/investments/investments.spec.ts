import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { API_URL } from '../../core/api.config';
import { Investments } from './investments';

const PORTFOLIO = [
  {
    id: 1, nome: 'PETR4', ticker: 'PETR4', classe: 'Ações', quantidade: 100, precoMedio: 30,
    investido: 3000, precoAtual: 40.69, atual: 4069, rendimento: 35.63,
    fonte: 'brapi', horario: '2026-12-18T21:00:00+00:00', desatualizada: false,
  },
];
const INDICATORS = { dolar: 5.42, selic: 14.25, ipca: 4.82, igpm: 3.9 };

// D1: a análise só pode ser pedida quando a carteira e os indicadores chegaram.
describe('Investments', () => {
  let fixture: ComponentFixture<Investments>;
  let http: HttpTestingController;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [Investments],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Investments);
    await fixture.whenStable();
  });

  afterEach(() => localStorage.clear());

  it('não chama a IA enquanto carteira e indicadores estão pendentes', async () => {
    http.expectNone(`${API_URL}/ia/analise`);

    http.expectOne(`${API_URL}/carteira`).flush(PORTFOLIO);
    await fixture.whenStable();
    http.expectNone(`${API_URL}/ia/analise`); // ainda faltam os indicadores

    http.expectOne(`${API_URL}/indicadores`).flush(INDICATORS);
    await fixture.whenStable();
    const request = http.expectOne(`${API_URL}/ia/analise`);
    expect(request.request.body.contexto.carteira.patrimonio).toBe(4069);
  });

  it('não chama a IA quando a carteira falha', async () => {
    http.expectOne(`${API_URL}/indicadores`).flush(INDICATORS);
    http.expectOne(`${API_URL}/carteira`).flush({ mensagem: 'fora do ar' }, { status: 500, statusText: 'Erro' });
    await fixture.whenStable();

    http.expectNone(`${API_URL}/ia/analise`);
    expect((fixture.nativeElement as HTMLElement).querySelector('[role=alert]')).toBeTruthy();
  });

  it('indicadores fora do ar não impedem a análise (vão sem eles)', async () => {
    http.expectOne(`${API_URL}/carteira`).flush(PORTFOLIO);
    http.expectOne(`${API_URL}/indicadores`).flush({}, { status: 503, statusText: 'Indisponível' });
    await fixture.whenStable();

    const request = http.expectOne(`${API_URL}/ia/analise`);
    expect(request.request.body.contexto.indicadores).toBeNull();
  });
});
