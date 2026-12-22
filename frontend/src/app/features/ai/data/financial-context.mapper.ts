// =====================================================================
// FINANCIAL CONTEXT MAPPER (conversão do contexto)
//
// O QUE FAZ: converte o FinancialContext (inglês) no corpo que a API
//            espera (português).
//
// A ORDEM DOS CAMPOS IMPORTA. A análise salva guarda o contexto como texto
// (contextKeyOf) e a tela compara os dois textos para saber se "os dados
// mudaram". Se a ordem mudar, todas as análises salvas parecem velhas.
// Por isso a conversão segue a ordem em que cada página montou o objeto.
// =====================================================================

import { toIndicatorsDto } from '../../indicators/data/indicators.mapper';
import { AssetClassTotal } from '../../investments/models/asset.model';
import { CategoryTotal } from '../../transactions/models/transaction.model';
import {
  AssetContext,
  FinancialContext,
  GoalContext,
  PortfolioContext,
  TransactionSummary,
} from '../models/financial-context.model';
import {
  CategoryTotalDto,
  FinancialContextDto,
  GoalContextDto,
  PortfolioContextDto,
  TransactionSummaryDto,
} from './financial-context.dto';

const toCategoryDto = (c: CategoryTotal): CategoryTotalDto => ({
  categoria: c.category,
  valor: c.amount,
  percentual: c.percentage,
});

const toSummaryDto = (s: TransactionSummary): TransactionSummaryDto => ({
  total: s.total,
  quantidade: s.count,
  porCategoria: s.byCategory.map(toCategoryDto),
  anterior: s.previous && { total: s.previous.total, porCategoria: s.previous.byCategory.map(toCategoryDto) },
});

const toGoalDto = (g: GoalContext): GoalContextDto => ({
  nome: g.name,
  alvo: g.target,
  guardado: g.saved,
  prazo: g.deadline,
  mesesRestantes: g.monthsLeft,
});

const toPortfolioDto = (p: PortfolioContext): PortfolioContextDto => ({
  patrimonio: p.netWorth,
  investido: p.invested,
  rentabilidade: p.returnPercentage,
  classes: p.classes.map((c: AssetClassTotal) => ({ classe: c.assetClass, valor: c.amount, percentual: c.percentage })),
  ativos: p.assets.map((a: AssetContext) => ({
    nome: a.name,
    classe: a.assetClass,
    atual: a.currentValue,
    rendimento: a.returnPercentage,
  })),
});

export function toFinancialContextDto(context: FinancialContext): FinancialContextDto {
  // Um conversor por campo. O tipo obriga a ter todos: campo novo sem conversor não compila.
  const converters: Record<keyof FinancialContext, () => Partial<FinancialContextDto>> = {
    period: () => ({ periodo: context.period }),
    monthInProgress: () => ({
      mesEmAndamento: context.monthInProgress && {
        dia: context.monthInProgress.day,
        diasNoMes: context.monthInProgress.daysInMonth,
      },
    }),
    income: () => ({ receitas: context.income && toSummaryDto(context.income) }),
    expenses: () => ({ despesas: context.expenses && toSummaryDto(context.expenses) }),
    averageMonthlySurplus: () => ({ sobraMediaMensal: context.averageMonthlySurplus }),
    averageMonthlyExpenses: () => ({ despesaMediaMensal: context.averageMonthlyExpenses }),
    goals: () => ({ metas: context.goals?.map(toGoalDto) }),
    profile: () => ({ perfil: context.profile }),
    portfolio: () => ({ carteira: context.portfolio && toPortfolioDto(context.portfolio) }),
    indicators: () => ({ indicadores: context.indicators && toIndicatorsDto(context.indicators) }),
  };

  const fields = Object.keys(context) as (keyof FinancialContext)[];
  return Object.assign({}, ...fields.map((field) => converters[field]()));
}

/** Assinatura do contexto: muda sempre que algum dado analisado muda. */
export function contextKeyOf(context: FinancialContext): string {
  return JSON.stringify(toFinancialContextDto(context));
}
