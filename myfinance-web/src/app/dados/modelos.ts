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

export type ClasseAtivo = 'Renda fixa' | 'Ações' | 'Fundos imobiliários' | 'ETFs' | 'Internacional';

export const CLASSES_DE_ATIVO: ClasseAtivo[] = ['Renda fixa', 'Ações', 'Fundos imobiliários', 'ETFs', 'Internacional'];

/** Um ativo da carteira. */
export interface Ativo {
  nome: string;
  classe: ClasseAtivo;
  investido: number;
  atual: number;
  /** Os campos abaixo vêm de GET /api/carteira; os dados de exemplo não têm. */
  ticker?: string | null;
  precoAtual?: number | null;
  /** brapi, yahoo, 'valor aplicado' ou 'sem cotação'. */
  fonte?: string;
  /** Horário da cotação (ISO). */
  horario?: string | null;
  /** true quando o preço não é o atual (fontes fora do ar). */
  desatualizada?: boolean;
}

/** Indicadores econômicos, no mesmo formato que a API devolve. */
export interface Indicadores {
  dolar: number | null;
  selic: number | null;
  /** IPCA acumulado em 12 meses (%). */
  ipca: number | null;
  /** IGP-M acumulado em 12 meses (%). */
  igpm: number | null;
}
