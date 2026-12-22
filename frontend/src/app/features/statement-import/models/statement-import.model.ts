import type { Proposal } from '../../proposals/models/proposal.model';

/** Como o arquivo foi lido. Os valores são os que a API devolve. */
export type StatementSource = 'ofx' | 'csv' | 'excel' | 'pdf-texto' | 'ocr';

export interface StatementImportResult {
  proposals: Proposal[];
  warnings: string[];
  source: StatementSource;
}

export const SOURCE_LABELS: Record<StatementSource, string> = {
  ofx: 'Lido do OFX',
  csv: 'Lido do CSV',
  excel: 'Lido da planilha',
  'pdf-texto': 'Lido do PDF pela IA',
  ocr: 'Lido por OCR e IA',
};
