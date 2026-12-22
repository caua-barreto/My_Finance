// =====================================================================
// FINANCIAL CONTEXT DTO (contexto como vai para a API)
//
// É exatamente o campo "contexto" dos pedidos a /api/ia.
//
// ATENÇÃO, FAN-IN DO RESUMO: o backend separa o contexto do Resumo em um
// contexto por área (backend: Ai/Analysis/ContextSplitter.cs) e reaproveita
// o cache das abas. Para isso os textos de "periodo" precisam bater:
//   features/goals       → 'os últimos 3 meses'
//   features/investments → 'a carteira atual'
// =====================================================================

import type { IndicatorsDto } from '../../indicators/data/indicators.dto';

export interface CategoryTotalDto {
  categoria: string;
  valor: number;
  percentual: number;
}

export interface TransactionSummaryDto {
  total: number;
  quantidade: number;
  porCategoria: CategoryTotalDto[];
  anterior: { total: number; porCategoria: CategoryTotalDto[] } | null;
}

export interface GoalContextDto {
  nome: string;
  alvo: number;
  guardado: number;
  prazo: string;
  mesesRestantes: number;
}

export interface PortfolioContextDto {
  patrimonio: number;
  investido: number;
  rentabilidade: number;
  classes: { classe: string; valor: number; percentual: number }[];
  ativos: { nome: string; classe: string; atual: number; rendimento: number }[];
}

export interface FinancialContextDto {
  periodo: string;
  mesEmAndamento?: { dia: number; diasNoMes: number };
  receitas?: TransactionSummaryDto;
  despesas?: TransactionSummaryDto;
  sobraMediaMensal?: number;
  despesaMediaMensal?: number;
  metas?: GoalContextDto[];
  perfil?: string;
  carteira?: PortfolioContextDto;
  indicadores?: IndicatorsDto | null;
}
