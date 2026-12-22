import { Transaction } from '../../transactions/models/transaction.model';
import { parseBold } from '../components/ai-text/ai-text-format';
import { FinancialContext } from '../models/financial-context.model';
import { monthlyAverages, monthsUntil, summarizeTransactions } from './financial-context';
import { simulateAnalysis, simulateAnswer, simulateChat, simulateEntryProposals, suggestGoals } from './simulated-ai';

const today = new Date(2026, 11, 19); // 19/12/2026

function entry(id: number, category: string, amount: number, date: string, type: 1 | 2): Transaction {
  return { id, description: category, category: category, amount: amount, date: `${date}T12:00:00`, type: type };
}

const december = [entry(1, 'Moradia', 2000, '2026-12-08', 2), entry(2, 'Lazer', 600, '2026-12-10', 2)];
const november = [entry(3, 'Moradia', 2000, '2026-11-08', 2), entry(4, 'Lazer', 200, '2026-11-10', 2)];

describe('financial context', () => {
  it('resume o período e guarda o anterior para comparar', () => {
    const summary = summarizeTransactions(december, november);
    expect(summary.total).toBe(2600);
    expect(summary.byCategory[0].category).toBe('Moradia');
    expect(summary.previous?.total).toBe(2200);
  });

  it('calcula médias só dos meses fechados', () => {
    const list = [...november, entry(5, 'Salário', 5000, '2026-11-05', 1), ...december];
    const averages = monthlyAverages(list, '2026-12', 1);
    expect(averages.surplus).toBe(5000 - 2200);
    expect(averages.expenses).toBe(2200);
  });

  it('conta os meses até o prazo, no mínimo 1', () => {
    expect(monthsUntil('2027-06', today)).toBe(6);
    expect(monthsUntil('2026-12', today)).toBe(1);
  });
});

describe('IA simulada', () => {
  const ctx: FinancialContext = {
    period: 'dez/26',
    expenses: summarizeTransactions(december, november),
  };

  it('aponta a maior categoria e a maior alta nas despesas', () => {
    const text = simulateAnalysis('despesas', ctx, today).topics.join(' ');
    expect(text).toContain('**Moradia**');
    expect(text).toContain('A maior alta foi em **Lazer**');
  });

  it('não diz que os gastos "caíram" quando o mês ainda está no meio', () => {
    const partialContext = { ...ctx, monthInProgress: { day: 10, daysInMonth: 31 }, expenses: summarizeTransactions([december[1]], november) };
    const text = simulateAnalysis('despesas', partialContext, today).topics.join(' ');
    expect(text).toContain('a comparação é parcial');
    expect(text).not.toContain('caíram');
  });

  it('sugere cortar em gasto flexível, nunca em moradia', () => {
    const reply = simulateAnswer(ctx, 'Onde dá pra cortar gastos?');
    expect(reply).toContain('O mais fácil de ajustar é Lazer');
  });

  it('avisa quando não há despesas', () => {
    const empty = simulateAnalysis('despesas', { period: 'jan/27', expenses: summarizeTransactions([], null) }, today);
    expect(empty.topics[0]).toContain('Não há despesas em jan/27');
  });

  it('sugere reserva quando não existe e respeita metas já criadas', () => {
    const withoutReserve = suggestGoals({ period: '', goals: [], averageMonthlyExpenses: 3000 }, today);
    expect(withoutReserve[0]).toMatchObject({ name: 'Reserva de emergência', target: 18000 });

    const withReserve = suggestGoals(
      { period: '', goals: [{ name: 'Reserva de emergência', target: 1, saved: 0, deadline: '2027-01', monthsLeft: 1 }] },
      today,
    );
    expect(withReserve.some((s) => s.name === 'Reserva de emergência')).toBe(false);
  });

  it('usa o "Sobre você" para sugerir metas', () => {
    const suggestions = suggestGoals({ period: '', goals: [], profile: 'Quero viajar para o Japão' }, today);
    expect(suggestions.map((s) => s.name)).toContain('Próxima viagem');
  });

  it('não sugere imóvel se já existe meta de apartamento', () => {
    const suggestions = suggestGoals(
      {
        period: '',
        profile: 'Quero comprar um apartamento',
        goals: [{ name: 'Entrada do apartamento', target: 1, saved: 0, deadline: '2030-01', monthsLeft: 36 }],
      },
      today,
    );
    expect(suggestions.map((s) => s.name)).not.toContain('Entrada do imóvel');
  });
});

describe('parseBold', () => {
  it('separa os trechos em negrito', () => {
    expect(parseBold('Gastou **R$ 10** em lazer')).toEqual([
      { text: 'Gastou ', bold: false },
      { text: 'R$ 10', bold: true },
      { text: ' em lazer', bold: false },
    ]);
  });
});

describe('lançamentos pelo chat simulado', () => {
  it('transforma frases em propostas de despesa e receita, sem gravar', () => {
    const p = simulateEntryProposals('Gastei 45 no iFood ontem e paguei 23,40 de Uber; recebi 1.200 de freela dia 5', today);

    expect(p.map((x) => x.transaction)).toEqual([
      { description: 'iFood', amount: 45, date: '2026-12-18T12:00:00', type: 2, category: 'Alimentação' },
      { description: 'Uber', amount: 23.4, date: '2026-12-19T12:00:00', type: 2, category: 'Transporte' },
      { description: 'Freela', amount: 1200, date: '2026-12-05T12:00:00', type: 1, category: 'Freelance' },
    ]);
    expect(p.every((x) => x.action === 'criar' && x.source === 'chat')).toBe(true);
  });

  it('mantém acentos da descrição', () => {
    expect(simulateEntryProposals('gastei 30 na farmácia.', today)[0].transaction).toMatchObject({ description: 'Farmácia', category: 'Saúde' });
  });

  it('dia no futuro vai para o mês anterior', () => {
    expect(simulateEntryProposals('gastei 10 na farmácia dia 25', today)[0].transaction!.date).toBe('2026-11-25T12:00:00');
  });

  it('pergunta comum continua respondida sem cartões', () => {
    const r = simulateChat({ period: 'dez/26' }, 'Como foi meu mês?', today);
    expect(r.proposals).toEqual([]);
    expect(r.text.length).toBeGreaterThan(0);
  });

  it('com lançamento, avisa que nada é gravado antes de confirmar', () => {
    const r = simulateChat({ period: 'dez/26' }, 'gastei 45 no ifood', today);
    expect(r.proposals.length).toBe(1);
    expect(r.text).toContain('Confira e confirme');
  });
});

