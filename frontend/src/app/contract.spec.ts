// =====================================================================
// CONTRATO DO FRONTEND
//
// O QUE FAZ: congela, letra por letra, o que o frontend troca com o mundo
//            de fora: o corpo dos pedidos à API e o formato dos dados
//            salvos no navegador (localStorage).
//
// POR QUE COMPARAR TEXTO: a análise salva guarda o contexto como texto.
// Se um campo mudar de nome OU de ordem, a tela passa a dizer "Os dados
// mudaram" para todo mundo, mesmo sem nada ter mudado.
//
// Se um teste daqui falhar, o errado é o código novo, não o texto esperado:
// existem dados reais salvos neste formato.
// =====================================================================

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Type } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Goals } from './features/goals/goals';
import { Overview } from './features/overview/overview';
import { Expenses } from './features/transactions/pages/expenses/expenses';

const API_URL = 'http://localhost:5036/api';

const TRANSACTIONS = [
  { id: 1, description: 'Salário', amount: 1000, date: '2026-12-05T12:00:00', type: 1, category: 'Salário' },
  { id: 2, description: 'Feira', amount: 250, date: '2026-12-06T12:00:00', type: 2, category: 'Mercado' },
  { id: 3, description: 'Aluguel', amount: 600, date: '2026-11-05T12:00:00', type: 2, category: 'Moradia' },
];
const PORTFOLIO = [
  {
    id: 1, nome: 'PETR4', ticker: 'PETR4', classe: 'Ações', quantidade: 10, precoMedio: 100,
    investido: 1000, precoAtual: 150, atual: 1500, rendimento: 50,
    fonte: 'brapi', horario: '2026-12-18T21:00:00+00:00', desatualizada: false,
  },
];
const INDICATORS = { dolar: 5.42, selic: 14.25, ipca: 4.82, igpm: null };

const SAVED_GOALS = '[{"id":1,"nome":"Bike","alvo":2000,"guardado":500,"prazo":"2027-06","origem":"ia"}]';

const EXPENSES_JSON =
  '"despesas":{"total":250,"quantidade":1,"porCategoria":[{"categoria":"Mercado","valor":250,"percentual":100}],' +
  '"anterior":{"total":600,"porCategoria":[{"categoria":"Moradia","valor":600,"percentual":100}]}}';
const GOALS_JSON = '"metas":[{"nome":"Bike","alvo":2000,"guardado":500,"prazo":"2027-06","mesesRestantes":6}]';

const OVERVIEW_CONTEXT =
  '{"periodo":"dez/26","mesEmAndamento":{"dia":22,"diasNoMes":31},' +
  '"receitas":{"total":1000,"quantidade":1,"porCategoria":[{"categoria":"Salário","valor":1000,"percentual":100}],' +
  '"anterior":{"total":0,"porCategoria":[]}},' +
  EXPENSES_JSON +
  ',"sobraMediaMensal":-200,"despesaMediaMensal":200,' +
  GOALS_JSON +
  ',"perfil":"Moro só.",' +
  '"carteira":{"patrimonio":1500,"investido":1000,"rentabilidade":50,' +
  '"classes":[{"classe":"Ações","valor":1500,"percentual":100}],' +
  '"ativos":[{"nome":"PETR4","classe":"Ações","atual":1500,"rendimento":50}]},' +
  '"indicadores":{"dolar":5.42,"selic":14.25,"ipca":4.82,"igpm":null}}';
const EXPENSES_CONTEXT = `{"periodo":"dez/26","mesEmAndamento":{"dia":22,"diasNoMes":31},${EXPENSES_JSON}}`;
const GOALS_CONTEXT = `{"periodo":"os últimos 3 meses",${GOALS_JSON},"perfil":"Moro só.","sobraMediaMensal":-200,"despesaMediaMensal":200}`;

const ANALYSIS =
  '{"topicos":["**Ritmo:** tudo certo"],"geradaEm":"2026-12-22T15:00:00Z",' +
  '"insights":[{"tom":"alerta","titulo":"Atenção ao mercado","texto":"Subiu"}],' +
  '"sugestoesDeMetas":[{"nome":"Curso","alvo":3000,"prazo":"2027-12","motivo":"porque sim"}],"paraOResumo":["destaque"]}';

const savedAnalysis = (section: string, analysis: string, context: string) =>
  `{"${section}":{"analise":${analysis},"chave":${JSON.stringify(context)}}}`;

const QUESTION = '{"autor":"voce","texto":"gastei 12 no pão","em":"2026-12-22T14:00:00.000Z"}';
const PROPOSAL =
  '{"acao":"criar","entidade":"transacao","id":null,' +
  '"transacao":{"descricao":"Pão","valor":12,"data":"2026-12-21T00:00:00","tipo":2,"categoria":"Mercado"},' +
  '"investimento":null,"motivo":"Você pediu","duplicada":false,"origem":"chat"}';
const savedConversation = (state: string) =>
  `{"despesas":[${QUESTION},{"autor":"ia","texto":"Confira:","em":"2026-12-22T14:00:01.000Z",` +
  `"propostas":[${PROPOSAL.slice(0, -1)},"estado":"${state}"}]}]}`;

describe('contrato do frontend (API e localStorage)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<unknown>;
  const element = () => fixture.nativeElement as HTMLElement;
  const text = () => element().textContent ?? '';
  const saved = (key: string) => localStorage.getItem(`myfinance:${key}`);
  const bodyOf = (request: { request: { body: unknown } }) => JSON.stringify(request.request.body);
  const button = (label: string) =>
    [...element().querySelectorAll('button')].find((b) => b.textContent?.trim() === label)!;

  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'], now: new Date(2026, 11, 22, 12, 30) });
    localStorage.clear();
    localStorage.setItem('myfinance:metas', SAVED_GOALS);
    localStorage.setItem('myfinance:perfil', '"Moro só."');
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    localStorage.clear();
    vi.useRealTimers();
  });

  async function open(page: Type<unknown>): Promise<void> {
    fixture = TestBed.createComponent(page);
    await fixture.whenStable();
    http.match(`${API_URL}/transactions`).forEach((r) => r.flush(TRANSACTIONS));
    http.match(`${API_URL}/carteira`).forEach((r) => r.flush(PORTFOLIO));
    http.match(`${API_URL}/indicadores`).forEach((r) => r.flush(INDICATORS));
    await fixture.whenStable();
  }

  it('resumo: corpo da análise e formato em que ela é salva', async () => {
    await open(Overview);
    const request = http.expectOne(`${API_URL}/ia/analise`);
    expect(bodyOf(request)).toBe(`{"secao":"resumo","contexto":${OVERVIEW_CONTEXT}}`);

    request.flush(JSON.parse(ANALYSIS));
    await fixture.whenStable();
    expect(saved('analises')).toBe(savedAnalysis('resumo', ANALYSIS, OVERVIEW_CONTEXT));
  });

  it('análise já salva abre sem chamar a IA e sem dizer que os dados mudaram', async () => {
    localStorage.setItem('myfinance:analises', savedAnalysis('resumo', ANALYSIS, OVERVIEW_CONTEXT));
    await open(Overview);

    http.expectNone(`${API_URL}/ia/analise`);
    expect(text()).toContain('tudo certo');
    expect(text()).toContain('Atenção ao mercado');
    expect(text()).not.toContain('Os dados mudaram');
  });

  it('análise salva com outro contexto avisa que os dados mudaram', async () => {
    localStorage.setItem('myfinance:analises', savedAnalysis('resumo', ANALYSIS, '{"periodo":"nov/26"}'));
    await open(Overview);
    expect(text()).toContain('Os dados mudaram');
  });

  it('análise no formato antigo ("paragrafos") conta como inexistente', async () => {
    localStorage.setItem('myfinance:analises', savedAnalysis('resumo', '{"paragrafos":["x"],"geradaEm":"2026-01-01"}', 'x'));
    await open(Overview);
    http.expectOne(`${API_URL}/ia/analise`);
  });

  it('metas: corpo da análise, sugestões salvas e formato da lista de metas', async () => {
    await open(Goals);
    const request = http.expectOne(`${API_URL}/ia/analise`);
    expect(bodyOf(request)).toBe(`{"secao":"metas","contexto":${GOALS_CONTEXT}}`);
    request.flush(JSON.parse(ANALYSIS));
    await fixture.whenStable();

    expect(text()).toContain('Sugerida pela IA'); // a origem "ia" da meta salva foi entendida
    button('Adicionar').click(); // aceita a meta sugerida
    // Aqui a ordem dos campos não importa: metas nunca são comparadas como texto.
    expect(JSON.parse(saved('metas')!)).toEqual([
      ...JSON.parse(SAVED_GOALS),
      { id: Date.now(), nome: 'Curso', alvo: 3000, guardado: 0, prazo: '2027-12', origem: 'ia' },
    ]);
  });

  it('chat: cartão salvo é confirmado com o mesmo JSON, e a conversa continua no mesmo formato', async () => {
    localStorage.setItem('myfinance:analises', savedAnalysis('despesas', ANALYSIS, EXPENSES_CONTEXT));
    localStorage.setItem('myfinance:conversas', savedConversation('pendente'));
    await open(Expenses);
    expect(text()).not.toContain('Os dados mudaram');

    button('Confirmar').click();
    const apply = http.expectOne(`${API_URL}/propostas/aplicar`);
    expect(bodyOf(apply)).toBe(`{"propostas":[${PROPOSAL}]}`);
    apply.flush({ transacoes: [], transacoesExcluidas: [], investimentos: [], investimentosExcluidos: [] });
    await fixture.whenStable();
    expect(saved('conversas')).toBe(savedConversation('confirmada'));

    const input = element().querySelector<HTMLInputElement>('input[placeholder="Pergunte sobre isso"]')!;
    input.value = 'e agora?';
    input.form!.dispatchEvent(new Event('submit', { cancelable: true }));
    const ask = http.expectOne(`${API_URL}/ia/conversa`);
    expect(bodyOf(ask)).toBe(
      `{"secao":"despesas","contexto":${EXPENSES_CONTEXT},"historico":[${QUESTION},` +
        '{"autor":"ia","texto":"Confira:","em":"2026-12-22T14:00:01.000Z"}],"pergunta":"e agora?"}',
    );
  });
});
