import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RevisaoImportacao } from './import-review';
import { API } from '../../../../core/api.config';


const RESULTADO = {
  origem: 'ofx',
  avisos: ['1 lançamento(s) já parecem existir no banco e vieram desmarcados.'],
  propostas: [
    { acao: 'criar', entidade: 'transacao', transacao: { descricao: 'IFOOD', valor: 45.9, data: '2026-12-03T00:00:00', tipo: 2, categoria: 'Alimentação fora' }, motivo: 'Lido do OFX', duplicada: false, origem: 'importacao' },
    { acao: 'criar', entidade: 'transacao', transacao: { descricao: 'Aluguel', valor: 2600, data: '2026-12-05T00:00:00', tipo: 2, categoria: 'Aluguel' }, motivo: 'Lido do OFX', duplicada: true, origem: 'importacao' },
  ],
};

describe('RevisaoImportacao', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.match(`${API}/carteira`).forEach((r) => r.flush([]));
    http.verify();
  });

  async function revisar() {
    const fixture = TestBed.createComponent(RevisaoImportacao);
    fixture.componentInstance.ler(new File(['x'], 'extrato.ofx'));
    http.expectOne(`${API}/importacao`).flush(RESULTADO);
    fixture.detectChanges();
    await fixture.whenStable();
    return fixture;
  }

  it('mostra a origem e deixa os duplicados desmarcados', async () => {
    const fixture = await revisar();
    const el: HTMLElement = fixture.nativeElement;

    expect(el.textContent).toContain('Lido do OFX');
    expect(el.textContent).toContain('já existe');
    const marcas = [...el.querySelectorAll<HTMLInputElement>('.linha input[type=checkbox]')].map((c) => c.checked);
    expect(marcas).toEqual([true, false]);
    expect(el.querySelector('.acoes .botao:not(.secundario)')?.textContent).toContain('Adicionar 1 lançamento');
  });

  it('envia só os marcados, com a categoria e o tipo editados', async () => {
    const fixture = await revisar();
    const el: HTMLElement = fixture.nativeElement;
    let concluidas = 0;
    fixture.componentInstance.concluida.subscribe((n) => (concluidas = n));

    const categoria = el.querySelector<HTMLInputElement>('.linha input.campo-texto')!;
    categoria.value = 'Delivery';
    categoria.dispatchEvent(new Event('change'));
    const tipo = el.querySelector<HTMLSelectElement>('.linha select')!;
    tipo.value = '1';
    tipo.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    el.querySelector<HTMLButtonElement>('.acoes .botao:not(.secundario)')!.click();

    const pedido = http.expectOne(`${API}/propostas/aplicar`);
    const enviadas = pedido.request.body.propostas;
    expect(enviadas.length).toBe(1);
    expect(enviadas[0].transacao).toMatchObject({ descricao: 'IFOOD', categoria: 'Delivery', tipo: 1 });
    pedido.flush({ transacoes: [], transacoesExcluidas: [], investimentos: [], investimentosExcluidos: [] });
    expect(concluidas).toBe(1);
  });

  it('mostra o erro da API e volta para escolher outro arquivo', async () => {
    const fixture = TestBed.createComponent(RevisaoImportacao);
    fixture.componentInstance.ler(new File(['x'], 'foto.png'));
    http.expectOne(`${API}/importacao`).flush({ mensagem: 'Para ler imagens e PDFs escaneados, instale o Tesseract' }, { status: 400, statusText: 'Bad Request' });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.erro')?.textContent).toContain('Tesseract');
    expect(fixture.nativeElement.querySelector('.soltar')).toBeTruthy();
  });
});
