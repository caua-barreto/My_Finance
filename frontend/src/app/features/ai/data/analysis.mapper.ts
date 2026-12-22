// =====================================================================
// ANALYSIS MAPPER (conversão da análise)
//
// Converte entre o formato da API / localStorage e o modelo do código.
//
// Os "?." existem por causa de análises antigas salvas no navegador, que
// não têm todos os campos: elas precisam ser lidas sem quebrar para
// isValidAnalysis poder descartá-las.
// =====================================================================

import { StorageCodec } from '../../../core/persisted-signal';
import { mapValues } from '../../../shared/object.utils';
import { FinancialAnalysis, SavedAnalysis, Section } from '../models/analysis.model';
import { FinancialAnalysisDto, SavedAnalysisDto } from './analysis.dto';

export type SavedAnalyses = Partial<Record<Section, SavedAnalysis>>;

export function toAnalysis(dto: FinancialAnalysisDto): FinancialAnalysis {
  return {
    topics: dto.topicos,
    generatedAt: dto.geradaEm,
    insights: dto.insights?.map((i) => ({ tone: i.tom, title: i.titulo, text: i.texto })),
    suggestedGoals: dto.sugestoesDeMetas?.map((g) => ({
      name: g.nome,
      target: g.alvo,
      deadline: g.prazo,
      reason: g.motivo,
    })),
    overviewHighlights: dto.paraOResumo,
  };
}

function toAnalysisDto(analysis: FinancialAnalysis): FinancialAnalysisDto {
  return {
    topicos: analysis.topics,
    geradaEm: analysis.generatedAt,
    insights: analysis.insights?.map((i) => ({ tom: i.tone, titulo: i.title, texto: i.text })),
    sugestoesDeMetas: analysis.suggestedGoals?.map((g) => ({
      nome: g.name,
      alvo: g.target,
      prazo: g.deadline,
      motivo: g.reason,
    })),
    paraOResumo: analysis.overviewHighlights,
  };
}

export const savedAnalysesCodec: StorageCodec<SavedAnalyses, Partial<Record<Section, SavedAnalysisDto>>> = {
  fromStorage: (stored) =>
    mapValues(stored, (dto) => ({ analysis: toAnalysis(dto.analise), contextKey: dto.chave })),
  toStorage: (analyses) =>
    mapValues(analyses, (saved) => ({ analise: toAnalysisDto(saved.analysis), chave: saved.contextKey })),
};
