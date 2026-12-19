// =====================================================================
// MODELOS COMPARTILHADOS
//
// Tipos de metas, investimentos e indicadores. Ficam aqui porque mais de
// uma tela (e a camada de IA) usa cada um deles.
// Os tipos de transações continuam em components/transacoes/transacao.model.ts.
// =====================================================================

/** Um objetivo de economia. */
export interface Meta {
  id: number;
  nome: string;
  alvo: number;
  guardado: number;
  prazo: string; // 'AAAA-MM'
  origem: 'manual' | 'ia'; // quem criou: o usuário ou uma sugestão aceita da IA
}

export type ClasseAtivo = 'Renda fixa' | 'Ações' | 'Fundos imobiliários' | 'Internacional';

/** Um ativo da carteira. */
export interface Ativo {
  nome: string;
  classe: ClasseAtivo;
  investido: number;
  atual: number;
}

/** Indicadores econômicos, no mesmo formato que a API devolve. */
export interface Indicadores {
  dolar: number;
  selic: number;
  ipca: number;
  igpm: number;
}
