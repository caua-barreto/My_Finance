// =====================================================================
// MODELOS DA CAMADA DE IA
//
// Formato do que a IA devolve (análise, insights, sugestões de metas) e
// das mensagens do chat. São os mesmos tipos que a futura API vai usar.
// =====================================================================

/** De qual aba a análise ou a conversa é. */
export type Secao = 'resumo' | 'receitas' | 'despesas' | 'metas' | 'investimentos';

/** Um destaque curto: um alerta, uma boa notícia ou uma sugestão. */
export interface Insight {
  tom: 'alerta' | 'positivo' | 'dica';
  titulo: string;
  texto: string;
}

/** Meta que a IA propõe; só vira meta de verdade se o usuário aceitar. */
export interface MetaSugerida {
  nome: string;
  alvo: number;
  prazo: string; // 'AAAA-MM'
  motivo: string;
}

/**
 * Resultado de uma análise.
 * Os parágrafos podem marcar trechos em **negrito**; o bloco de análise
 * transforma isso em <strong> sem usar innerHTML.
 */
export interface Analise {
  paragrafos: string[];
  geradaEm: string; // ISO
  insights: Insight[];
  sugestoesDeMetas: MetaSugerida[];
}

/** Uma mensagem do chat. */
export interface Mensagem {
  autor: 'voce' | 'ia';
  texto: string;
  em: string; // ISO
}

/** Trecho de texto, em negrito ou não. */
export interface Segmento {
  texto: string;
  forte: boolean;
}

/** 'Gastou **R$ 10** em lazer' → [{Gastou }, {R$ 10, forte}, { em lazer}] */
export function segmentar(paragrafo: string): Segmento[] {
  return paragrafo
    .split('**')
    .map((texto, i) => ({ texto, forte: i % 2 === 1 }))
    .filter((s) => s.texto.length > 0);
}
