import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_URL } from '../../../../core/api.config';
import { ImportReview } from './import-review';


const RESULT = {
  origem: 'ofx',
  avisos: ['1 lançamento(s) já parecem existir no banco e vieram desmarcados.'],
  propostas: [
    { acao: 'criar', entidade: 'transacao', transacao: { descricao: 'IFOOD', valor: 45.9, data: '2026-12-03T00:00:00', tipo: 2, categoria: 'Alimentação fora' }, motivo: 'Lido do OFX', duplicada: false, origem: 'importacao' },
    { acao: 'criar', entidade: 'transacao', transacao: { descricao: 'Aluguel', valor: 2600, data: '2026-12-05T00:00:00', tipo: 2, categoria: 'Aluguel' }, motivo: 'Lido do OFX', duplicada: true, origem: 'importacao' },
  ],
};

describe('ImportReview', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.match(`${API_URL}/carteira`).forEach((r) => r.flush([]));
    http.verify();
  });

  async function review() {
    const fixture = TestBed.createComponent(ImportReview);
    fixture.componentInstance.readFile(new File(['x'], 'extrato.ofx'));
    http.expectOne(`${API_URL}/importacao`).flush(RESULT);
    fixture.detectChanges();
    await fixture.whenStable();
    return fixture;
  }

  it('mostra a origem e deixa os duplicados desmarcados', async () => {
    const fixture = await review();
    const el: HTMLElement = fixture.nativeElement;

    expect(el.textContent).toContain('Lido do OFX');
    expect(el.textContent).toContain('já existe');
    const checks = [...el.querySelectorAll<HTMLInputElement>('.row input[type=checkbox]')].map((c) => c.checked);
    expect(checks).toEqual([true, false]);
    expect(el.querySelector('.actions .button:not(.secondary)')?.textContent).toContain('Adicionar 1 lançamento');
  });

  it('envia só os marcados, com a categoria e o tipo editados', async () => {
    const fixture = await review();
    const el: HTMLElement = fixture.nativeElement;
    let completed = 0;
    fixture.componentInstance.completed.subscribe((n) => (completed = n));

    const category = el.querySelector<HTMLInputElement>('.row input.text-field')!;
    category.value = 'Delivery';
    category.dispatchEvent(new Event('change'));
    const type = el.querySelector<HTMLSelectElement>('.row select')!;
    type.value = '1';
    type.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    el.querySelector<HTMLButtonElement>('.actions .button:not(.secondary)')!.click();

    const request = http.expectOne(`${API_URL}/propostas/aplicar`);
    const sent = request.request.body.propostas;
    expect(sent.length).toBe(1);
    expect(sent[0].transacao).toMatchObject({ descricao: 'IFOOD', categoria: 'Delivery', tipo: 1 });
    request.flush({ transacoes: [], transacoesExcluidas: [], investimentos: [], investimentosExcluidos: [] });
    expect(completed).toBe(1);
  });

  it('mostra o erro da API e volta para escolher outro arquivo', async () => {
    const fixture = TestBed.createComponent(ImportReview);
    fixture.componentInstance.readFile(new File(['x'], 'foto.png'));
    http.expectOne(`${API_URL}/importacao`).flush({ mensagem: 'Para ler imagens e PDFs escaneados, instale o Tesseract' }, { status: 400, statusText: 'Bad Request' });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.error')?.textContent).toContain('Tesseract');
    expect(fixture.nativeElement.querySelector('.drop-zone')).toBeTruthy();
  });
});
