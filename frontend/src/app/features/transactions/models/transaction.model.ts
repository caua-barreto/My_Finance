// =====================================================================
// TRANSACTION MODEL (modelos de transações)
//
// Tipos usados por todos os componentes da feature "transactions".
// Os mesmos componentes servem para Receitas e Despesas: a página só
// informa o lado ('receita' ou 'despesa') e o resto é igual.
//
// LEGENDA:
//   kind = lado do dinheiro, como texto ('receita' | 'despesa')
//   type = o mesmo lado, como número (1 | 2): é o que o banco guarda
// =====================================================================

/**
 * Qual lado do dinheiro a página mostra. Os valores ficam em português porque
 * aparecem na tela ("Adicionar despesa") e vão para a API (?aba=despesa).
 */
export type TransactionKind = 'receita' | 'despesa';

export const TRANSACTION_KIND = { income: 'receita', expense: 'despesa' } as const;

/** Número que o backend usa para cada lado (enum TransactionType do C#). */
export const TRANSACTION_TYPE_CODE: Record<TransactionKind, number> = {
  receita: 1,
  despesa: 2,
};

/** Uma transação exatamente como a API devolve em GET /api/transactions. */
export interface Transaction {
  id: number;
  description: string | null;
  amount: number;
  date: string; // ex.: "2026-12-17T20:00:00"
  type: number; // 1 = receita, 2 = despesa
  category: string | null;
}

/** Como os valores aparecem: em reais ou em % do total do período. */
export type DisplayUnit = 'amount' | 'percentage';

/**
 * Filtros escolhidos pelo usuário. Ficam no painel e valem
 * ao mesmo tempo para o gráfico e para a tabela.
 *
 * period pode ser:
 *  - 'AAAA-MM'       → um mês específico (ex.: '2026-12')
 *  - 'last-3-months' → mês atual e os dois anteriores
 *  - 'all'           → sem filtro de data
 *  - 'custom'        → usa as datas "from" e "to"
 */
export interface FilterState {
  period: string;
  from: string; // 'AAAA-MM-DD', só no período personalizado
  to: string; // 'AAAA-MM-DD', só no período personalizado
  category: string | null; // null = todas as categorias
  unit: DisplayUnit;
}

/** Soma de uma categoria dentro do período (usada pelo gráfico e pela IA). */
export interface CategoryTotal {
  category: string;
  amount: number;
  percentage: number; // de 0 a 100
}

/** Nome exibido quando a transação não tem categoria. */
export const NO_CATEGORY = 'Sem categoria';
