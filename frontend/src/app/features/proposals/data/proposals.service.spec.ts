import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { TransacoesService } from '../../transactions/data/transactions.service';
import { Transacao } from '../../transactions/models/transaction.model';
import { Proposta, PropostasService, descreverProposta, mensagemDaFalha } from './proposals.service';
import { API } from '../../../core/api.config';


const ifood: Transacao = { id: 7, description: 'iFood', amount: 45, date: '2026-12-18T12:00:00', type: 2, category: 'Alimentação fora' };
const mercado: Transacao = { id: 8, description: 'Mercado', amount: 300, date: '2026-12-10T12:00:00', type: 2, category: 'Mercado' };

describe('PropostasService', () => {
  let service: PropostasService;
  let transacoes: TransacoesService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(PropostasService);
    transacoes = TestBed.inject(TransacoesService);
    http = TestBed.inject(HttpTestingController);
    http.match(`${API}/carteira`).forEach((r) => r.flush([])); // carteira carrega ao iniciar
  });

  afterEach(() => http.verify());

  it('aplica as propostas e atualiza as telas: alteradas substituem, excluídas somem, novas entram', () => {
    const lote: Proposta[] = [{ acao: 'alterar', entidade: 'transacao', id: 7, transacao: { valor: 54 } }];
    service.aplicar(lote).subscribe();

    const pedido = http.expectOne(`${API}/propostas/aplicar`);
    expect(pedido.request.body).toEqual({ propostas: lote });
    const novo: Transacao = { ...mercado, id: 9, description: 'Padaria', amount: 12 };
    pedido.flush({ transacoes: [{ ...ifood, amount: 54 }, novo], transacoesExcluidas: [8], investimentos: [], investimentosExcluidos: [] });

    const lista = transacoes.juntar([ifood, mercado]);
    expect(lista.map((t) => [t.id, t.amount])).toEqual([[7, 54], [9, 12]]);
  });

  it('recarrega a carteira quando um investimento muda', () => {
    service.aplicar([{ acao: 'excluir', entidade: 'investimento', id: 3 }]).subscribe();
    http.expectOne(`${API}/propostas/aplicar`).flush({ transacoes: [], transacoesExcluidas: [], investimentos: [], investimentosExcluidos: [3] });
    http.expectOne(`${API}/carteira`).flush([]);
  });

  it('importa enviando o arquivo como formulário', () => {
    const arquivo = new File(['OFXHEADER:100'], 'extrato.ofx');
    let origem = '';
    service.importar(arquivo).subscribe((r) => (origem = r.origem));

    const pedido = http.expectOne(`${API}/importacao`);
    expect(pedido.request.body instanceof FormData).toBe(true);
    expect((pedido.request.body as FormData).get('arquivo')).toBeTruthy();
    pedido.flush({ propostas: [], avisos: [], origem: 'ofx' });
    expect(origem).toBe('ofx');
  });

  it('informa a aba de origem da importação', () => {
    service.importar(new File(['x'], 'receitas.csv'), 'receita').subscribe();
    const pedido = http.expectOne((r) => r.url === `${API}/importacao`);
    expect(pedido.request.params.get('aba')).toBe('receita');
    pedido.flush({ propostas: [], avisos: [], origem: 'csv' });
  });
});

/** O Intl separa "R$" do número com espaço não separável. */
const comEspacos = (d: { titulo: string; detalhe: string }) => ({ ...d, detalhe: d.detalhe.replace(/\s/g, ' ') });

describe('descreverProposta e mensagemDaFalha', () => {
  it('descreve criar, corrigir e excluir', () => {
    expect(comEspacos(descreverProposta({ acao: 'criar', entidade: 'transacao', transacao: { descricao: 'iFood', valor: 45, data: '2026-12-18T00:00:00', tipo: 2, categoria: 'Alimentação fora' } })))
      .toEqual({ titulo: 'Adicionar despesa', detalhe: 'iFood · R$ 45,00 · 18/12/2026 · Alimentação fora' });
    expect(comEspacos(descreverProposta({ acao: 'alterar', entidade: 'transacao', id: 7, transacao: { valor: 54 } })).detalhe).toBe('valor: R$ 54,00');
    expect(descreverProposta({ acao: 'excluir', entidade: 'investimento', id: 3, investimento: { ticker: 'PETR4', quantidade: 100 } }))
      .toEqual({ titulo: 'Excluir investimento', detalhe: 'PETR4 · 100 cotas' });
  });

  it('usa a primeira mensagem de erro da API', () => {
    expect(mensagemDaFalha({ status: 400, error: { erros: [{ indice: 0, mensagem: 'A data não pode ser futura.' }] } }, 'x')).toBe('A data não pode ser futura.');
    expect(mensagemDaFalha({ status: 0 }, 'x')).toContain('API');
    expect(mensagemDaFalha({ status: 500 }, 'padrão')).toBe('padrão');
  });
});
