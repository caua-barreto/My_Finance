// =====================================================================
// MODELOS DA CAMADA DE IA
//
// Formato do que a IA devolve (análise, insights, sugestões de metas) e
// das mensagens do chat. São os mesmos tipos que a futura API vai usar.
// =====================================================================

/** De qual aba a análise ou a conversa é. */
import type { Proposta } from '../../proposals/data/proposals.service';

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
 * Os tópicos podem marcar trechos em **negrito**; o bloco de análise
 * transforma isso em <strong> sem usar innerHTML.
 */
export interface Analise {
  /** 3 a 5 tópicos curtos, cada um no formato '**Rótulo:** frase'. */
  topicos: string[];
  geradaEm: string; // ISO
  insights: Insight[];
  sugestoesDeMetas: MetaSugerida[];
}

/** Uma mensagem do chat. */
export interface Mensagem {
  autor: 'voce' | 'ia';
  texto: string;
  em: string; // ISO
  /** Mudanças que a IA propôs nesta resposta; cada uma vira um cartão. */
  propostas?: PropostaNoChat[];
}

/** Proposta do chat com o que a pessoa decidiu (salvo junto da conversa). */
export interface PropostaNoChat extends Proposta {
  estado: 'pendente' | 'confirmada' | 'descartada';
  erro?: string;
}

/** Resposta de /api/ia/conversa. */
export interface RespostaDaConversa {
  texto: string;
  propostas: Proposta[];
}

/** Trecho de texto, em negrito ou não. */
export interface Segmento {
  texto: string;
  forte: boolean;
}

/** 'Gastou **R$ 10** em lazer' → [{Gastou }, {R$ 10, forte}, { em lazer}] */
export function segmentar(paragrafo: string): Segmento[] {
  const partes = paragrafo.split('**');
  // "**" sem par: mostra o texto sem negrito, em vez de asteriscos soltos.
  if (partes.length % 2 === 0) return paragrafo ? [{ texto: partes.join(''), forte: false }] : [];
  return partes.map((texto, i) => ({ texto, forte: i % 2 === 1 })).filter((s) => s.texto.length > 0);
}

/**
 * Análises salvas no formato antigo (com "paragrafos") não têm "topicos":
 * são tratadas como inexistentes e geradas de novo.
 */
export function analiseValida(analise: unknown): analise is Analise {
  return Array.isArray((analise as Analise | null)?.topicos);
}

/** Um bloco de texto da IA: parágrafo comum ou lista (linhas que começam com "- "). */
export type BlocoDeTexto = { tipo: 'paragrafo'; trechos: Segmento[] } | { tipo: 'lista'; itens: Segmento[][] };

/**
 * Divide um texto da IA em parágrafos e listas, já com o negrito separado.
 * 'Veja:\n- **A** 10\n- B' → [parágrafo "Veja:", lista [A 10, B]]
 */
export function blocosDeTexto(texto: string): BlocoDeTexto[] {
  const blocos: BlocoDeTexto[] = [];
  for (const linha of texto.split('\n')) {
    const limpa = linha.trim();
    if (!limpa) continue;
    const item = /^[-•*]\s+(.*)$/.exec(limpa);
    const anterior = blocos.at(-1);
    if (item) {
      if (anterior?.tipo === 'lista') anterior.itens.push(segmentar(item[1]));
      else blocos.push({ tipo: 'lista', itens: [segmentar(item[1])] });
    } else {
      blocos.push({ tipo: 'paragrafo', trechos: segmentar(limpa) });
    }
  }
  return blocos;
}

