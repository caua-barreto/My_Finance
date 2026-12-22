import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { API_URL } from '../../core/api.config';
import { Goals } from './goals';

describe('Goals', () => {
  let fixture: ComponentFixture<Goals>;
  let http: HttpTestingController;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [Goals],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Goals);
    await fixture.whenStable();
  });

  afterEach(() => localStorage.clear());

  // D1: antes, a falha virava lista vazia e a IA analisava uma sobra de R$ 0,00.
  it('falha nas transações vira aviso e nada vai para a IA', async () => {
    http.expectOne(`${API_URL}/transactions`).flush({}, { status: 500, statusText: 'Erro' });
    await fixture.whenStable();

    http.expectNone(`${API_URL}/ia/analise`);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Não foi possível carregar as transações');
  });

  it('com as transações, a análise é pedida uma vez', async () => {
    http.expectOne(`${API_URL}/transactions`).flush([]);
    await fixture.whenStable();
    http.expectOne(`${API_URL}/ia/analise`);
  });
});
