import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_URL } from '../../../core/api.config';
import { StatementImportService } from './statement-import.service';

describe('StatementImportService', () => {
  let service: StatementImportService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(StatementImportService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('importa enviando o arquivo como formulário', () => {
    const file = new File(['OFXHEADER:100'], 'extrato.ofx');
    let source = '';
    service.read(file).subscribe((r) => (source = r.source));

    const request = http.expectOne(`${API_URL}/importacao`);
    expect(request.request.body instanceof FormData).toBe(true);
    expect((request.request.body as FormData).get('arquivo')).toBeTruthy();
    request.flush({ propostas: [], avisos: [], origem: 'ofx' });
    expect(source).toBe('ofx');
  });

  it('informa a aba de origem da importação', () => {
    service.read(new File(['x'], 'receitas.csv'), 'receita').subscribe();
    const request = http.expectOne((r) => r.url === `${API_URL}/importacao`);
    expect(request.request.params.get('aba')).toBe('receita');
    request.flush({ propostas: [], avisos: [], origem: 'csv' });
  });
});
