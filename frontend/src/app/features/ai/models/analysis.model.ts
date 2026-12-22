// =====================================================================
// ANALYSIS MODEL (modelo da análise)
//
// O que a IA devolve sobre uma aba: tópicos, destaques e metas sugeridas.
//
// LEGENDA:
//   section  = de qual aba é a análise ou a conversa. Os valores ficam em
//              português: são os da API e as chaves dos dados já salvos.
//   insight  = destaque curto que aparece no Resumo
//   tone     = o tipo do destaque (alerta, boa notícia ou sugestão)
// =====================================================================

export type Section = 'resumo' | 'receitas' | 'despesas' | 'metas' | 'investimentos';

export const INSIGHT_TONE = { warning: 'alerta', positive: 'positivo', tip: 'dica' } as const;
export type InsightTone = (typeof INSIGHT_TONE)[keyof typeof INSIGHT_TONE];

/** Um destaque curto: um alerta, uma boa notícia ou uma sugestão. */
export interface Insight {
  tone: InsightTone;
  title: string;
  text: string;
}

/** Meta que a IA propõe; só vira meta de verdade se o usuário aceitar. */
export interface SuggestedGoal {
  name: string;
  target: number;
  deadline: string; // 'AAAA-MM'
  reason: string;
}

/**
 * Resultado de uma análise.
 * Os tópicos podem marcar trechos em **negrito**; o componente ai-text
 * transforma isso em <strong> sem usar innerHTML.
 */
export interface FinancialAnalysis {
  /** 3 a 5 tópicos curtos, cada um no formato '**Rótulo:** frase'. */
  topics: string[];
  generatedAt: string; // ISO
  insights: Insight[];
  suggestedGoals: SuggestedGoal[];
  /** Frases que o backend usa no Resumo. A tela só guarda e não mostra. */
  overviewHighlights?: string[] | null;
}

/** Análise guardada junto com a "assinatura" dos dados que a geraram. */
export interface SavedAnalysis {
  analysis: FinancialAnalysis;
  contextKey: string;
}

/**
 * Análises salvas no formato antigo (com "paragrafos") não têm tópicos:
 * são tratadas como inexistentes e geradas de novo.
 */
export function isValidAnalysis(analysis: FinancialAnalysis | null | undefined): boolean {
  return Array.isArray(analysis?.topics);
}
