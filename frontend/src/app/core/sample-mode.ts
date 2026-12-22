// =====================================================================
// DADOS DE EXEMPLO
//
// Usados enquanto o frontend é desenvolvido sem a API.
// Cada parte do app tem a sua chave: true usa os dados daqui, false usa a API.
// =====================================================================

import { Transacao } from '../features/transactions/models/transaction.model';
import { Ativo, Indicadores, Meta } from './models';

/** Transações de exemplo em vez de GET/POST /api/transactions. */
export const TRANSACOES_DE_EXEMPLO = false;

/** Indicadores de exemplo em vez de GET /api/indicadores. */
export const INDICADORES_FIXOS = false;

/** Carteira de exemplo em vez de GET /api/carteira (que busca as cotações na brapi e no Yahoo). */
export const CARTEIRA_DE_EXEMPLO = false;

/**
 * Com true, as análises e o chat vêm de ia/ia.simulada.ts, sem chamar nenhum modelo.
 * Com false, vêm do backend (/api/ia), que usa o DeepSeek.
 */
export const USAR_IA_SIMULADA = false;

/** Lançamentos que se repetem todo mês: [descrição, categoria, valor, dia, tipo]. */
const MENSAIS: [string, string, number, number, 1 | 2][] = [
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
const AVULSOS: [string, string, number, number, 1 | 2, number][] = [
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
function variar(valor: number, semente: number): number {
  const fator = 1 + (((semente * 37) % 17) - 8) / 100; // de -8% a +8%
  return Math.round(valor * fator * 100) / 100;
}

/** Gera seis meses de lançamentos terminando no mês atual. */
export function transacoesDeExemplo(hoje = new Date()): Transacao[] {
  const lista: Transacao[] = [];
  let id = 1;

  const data = (mesesAtras: number, dia: number) => {
    const d = new Date(hoje.getFullYear(), hoje.getMonth() - mesesAtras, dia, 12);
    // no mês atual, nada depois de hoje
    if (mesesAtras === 0 && d > hoje) d.setDate(Math.max(1, hoje.getDate()));
    return d.toISOString().slice(0, 19);
  };

  for (let m = 0; m < 6; m++) {
    MENSAIS.forEach(([descricao, categoria, valor, dia, tipo], i) => {
      const fixo = descricao === 'Salário' || categoria === 'Moradia';
      lista.push({
        id: id++,
        description: descricao,
        category: categoria,
        amount: fixo ? valor : variar(valor, m * 13 + i),
        date: data(m, dia),
        type: tipo,
      });
    });
  }

  for (const [descricao, categoria, valor, dia, tipo, m] of AVULSOS) {
    lista.push({ id: id++, description: descricao, category: categoria, amount: valor, date: data(m, dia), type: tipo });
  }

  return lista;
}

/** Indicadores econômicos no mesmo formato da API. */
export const INDICADORES_DE_EXEMPLO: Indicadores = {
  dolar: 5.42,
  selic: 14.25,
  ipca: 4.68,
  igpm: 3.91,
};

/** Carteira de exemplo (valores fictícios, não são cotações reais). */
export const ATIVOS_DE_EXEMPLO: Ativo[] = [
  { nome: 'Tesouro Selic 2029', classe: 'Renda fixa', investido: 18000, atual: 19840 },
  { nome: 'CDB 110% CDI', classe: 'Renda fixa', investido: 10000, atual: 10920 },
  { nome: 'Tesouro IPCA+ 2035', classe: 'Renda fixa', investido: 6000, atual: 6410 },
  { nome: 'ITSA4', classe: 'Ações', investido: 4200, atual: 4785 },
  { nome: 'WEGE3', classe: 'Ações', investido: 3800, atual: 3620 },
  { nome: 'BBAS3', classe: 'Ações', investido: 2500, atual: 2910 },
  { nome: 'HGLG11', classe: 'Fundos imobiliários', investido: 3200, atual: 3345 },
  { nome: 'MXRF11', classe: 'Fundos imobiliários', investido: 2000, atual: 1960 },
  { nome: 'IVVB11', classe: 'Internacional', investido: 5000, atual: 5890 },
];

/** Chave 'AAAA-MM' daqui a n meses. */
export function daquiAMeses(meses: number, hoje = new Date()): string {
  const d = new Date(hoje.getFullYear(), hoje.getMonth() + meses, 1);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
}

/** Metas iniciais, usadas só na primeira visita (depois valem as salvas). */
export function metasDeExemplo(): Meta[] {
  return [
    { id: 1, nome: 'Reserva de emergência', alvo: 30000, guardado: 21400, prazo: daquiAMeses(8), origem: 'manual' },
    { id: 2, nome: 'Viagem para o Chile', alvo: 9000, guardado: 3150, prazo: daquiAMeses(10), origem: 'manual' },
    { id: 3, nome: 'Notebook novo', alvo: 7500, guardado: 7500, prazo: daquiAMeses(1), origem: 'manual' },
    { id: 4, nome: 'Entrada do apartamento', alvo: 80000, guardado: 12600, prazo: daquiAMeses(36), origem: 'manual' },
  ];
}
