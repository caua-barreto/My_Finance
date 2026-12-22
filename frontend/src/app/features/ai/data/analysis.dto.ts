import type { InsightTone } from '../models/analysis.model';

/** Resposta de POST /api/ia/analise. É salva no navegador neste mesmo formato. */
export interface FinancialAnalysisDto {
  topicos: string[];
  geradaEm: string;
  insights: { tom: InsightTone; titulo: string; texto: string }[];
  sugestoesDeMetas: { nome: string; alvo: number; prazo: string; motivo: string }[];
  paraOResumo?: string[] | null;
}

/** Item de 'myfinance:analises' no localStorage. */
export interface SavedAnalysisDto {
  analise: FinancialAnalysisDto;
  chave: string;
}
