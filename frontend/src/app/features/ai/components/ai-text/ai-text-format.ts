// =====================================================================
// AI TEXT FORMAT (formatação do texto da IA)
//
// O QUE FAZ: lê a formatação simples que a IA usa e devolve pedaços que o
//            componente ai-text desenha.
//
//   '**negrito**'  → segmento com bold = true
//   '- item'       → item de lista
//
// LEGENDA:
//   segment = trecho de uma linha, em negrito ou não
//   block   = um parágrafo inteiro ou uma lista inteira
// =====================================================================

export interface TextSegment {
  text: string;
  bold: boolean;
}

/** 'Gastou **R$ 10** em lazer' → [{Gastou }, {R$ 10, bold}, { em lazer}] */
export function parseBold(paragraph: string): TextSegment[] {
  const parts = paragraph.split('**');
  // "**" sem par: mostra o texto sem negrito, em vez de asteriscos soltos.
  if (parts.length % 2 === 0) return paragraph ? [{ text: parts.join(''), bold: false }] : [];
  return parts.map((text, i) => ({ text, bold: i % 2 === 1 })).filter((s) => s.text.length > 0);
}

/** Um bloco de texto da IA: parágrafo comum ou lista (linhas que começam com "- "). */
export type TextBlock = { type: 'paragraph'; segments: TextSegment[] } | { type: 'list'; items: TextSegment[][] };

/**
 * Divide um texto da IA em parágrafos e listas, já com o negrito separado.
 * 'Veja:\n- **A** 10\n- B' → [parágrafo "Veja:", lista [A 10, B]]
 */
export function parseTextBlocks(text: string): TextBlock[] {
  const blocks: TextBlock[] = [];
  for (const line of text.split('\n')) {
    const trimmed = line.trim();
    if (!trimmed) continue;
    const item = /^[-•*]\s+(.*)$/.exec(trimmed);
    const previous = blocks.at(-1);
    if (item) {
      if (previous?.type === 'list') previous.items.push(parseBold(item[1]));
      else blocks.push({ type: 'list', items: [parseBold(item[1])] });
    } else {
      blocks.push({ type: 'paragraph', segments: parseBold(trimmed) });
    }
  }
  return blocks;
}
