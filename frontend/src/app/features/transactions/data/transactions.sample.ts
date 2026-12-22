// =====================================================================
// TRANSACTIONS SAMPLE (transações de exemplo)
//
// Seis meses de lançamentos fictícios, usados quando
// USE_SAMPLE_TRANSACTIONS está ligado e pelos scripts de demonstração.
// =====================================================================

import { Transaction } from '../models/transaction.model';

/** Lançamentos que se repetem todo mês: [descrição, categoria, valor, dia, tipo: 1 = receita, 2 = despesa]. */
const MONTHLY: [string, string, number, number, 1 | 2][] = [
  ['Salário', 'Salário', 6200, 5, 1],
  ['Projeto freelance', 'Freelance', 1450, 18, 1],
  ['Aluguel', 'Moradia', 1800, 8, 2],
  ['Condomínio', 'Moradia', 420, 10, 2],
  ['Conta de luz', 'Contas', 185, 12, 2],
  ['Internet', 'Contas', 110, 14, 2],
  ['Supermercado', 'Alimentação', 640, 6, 2],
  ['Feira', 'Alimentação', 160, 20, 2],
  ['Restaurante', 'Lazer', 210, 16, 2],
  ['Academia', 'Saúde', 120, 3, 2],
  ['Combustível', 'Transporte', 280, 11, 2],
  ['Streaming', 'Assinaturas', 55, 22, 2],
];

/** Lançamentos avulsos, com o mês relativo (0 = atual, 1 = mês passado...). */
const ONE_OFF: [string, string, number, number, 1 | 2, number][] = [
  ['Dividendos', 'Investimentos', 312, 15, 1, 0],
  ['Venda de bicicleta', 'Outros', 900, 9, 1, 2],
  ['Farmácia', 'Saúde', 86, 7, 2, 0],
  ['Presente de aniversário', 'Lazer', 180, 4, 2, 1],
  ['Uber', 'Transporte', 64, 19, 2, 0],
  ['Curso online', 'Educação', 297, 2, 2, 1],
  ['Livros', 'Educação', 120, 17, 2, 3],
  ['Cinema', 'Lazer', 70, 13, 2, 0],
  ['Manutenção do carro', 'Transporte', 750, 21, 2, 4],
  ['13º salário', 'Salário', 3100, 15, 1, 0],
];

/** Pequena variação determinística para os meses não ficarem iguais. */
function vary(amount: number, seed: number): number {
  const factor = 1 + (((seed * 37) % 17) - 8) / 100; // de -8% a +8%
  return Math.round(amount * factor * 100) / 100;
}

/** Gera seis meses de lançamentos terminando no mês atual. */
export function sampleTransactions(today = new Date()): Transaction[] {
  const list: Transaction[] = [];
  let id = 1;

  const dateOf = (monthsAgo: number, day: number) => {
    const d = new Date(today.getFullYear(), today.getMonth() - monthsAgo, day, 12);
    // no mês atual, nada depois de hoje
    if (monthsAgo === 0 && d > today) d.setDate(Math.max(1, today.getDate()));
    return d.toISOString().slice(0, 19);
  };

  for (let m = 0; m < 6; m++) {
    MONTHLY.forEach(([description, category, amount, day, type], i) => {
      const isFixed = description === 'Salário' || category === 'Moradia';
      list.push({
        id: id++,
        description,
        category,
        amount: isFixed ? amount : vary(amount, m * 13 + i),
        date: dateOf(m, day),
        type,
      });
    });
  }

  for (const [description, category, amount, day, type, m] of ONE_OFF) {
    list.push({ id: id++, description, category, amount, date: dateOf(m, day), type });
  }

  return list;
}
