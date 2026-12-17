// =====================================================================
// MODELOS DE TRANSAÇÕES
//
// Tipos usados por todos os componentes da pasta "transacoes".
// Os mesmos componentes servem para Receitas e Despesas: a página só
// informa o tipo ('receita' ou 'despesa') e o resto é igual.
// =====================================================================

/** Qual lado do dinheiro a página mostra. */
export type TipoTransacao = 'receita' | 'despesa';

/** Número que o backend usa para cada tipo (enum TransactionType do C#). */
export const CODIGO_API: Record<TipoTransacao, number> = {
  receita: 1,
  despesa: 2,
};

/** Uma transação exatamente como a API devolve em GET /api/transactions. */
export interface Transacao {
  id: number;
  description: string | null;
  amount: number;
  date: string; // ex.: "2026-12-17T20:00:00"
  type: number; // 1 = receita, 2 = despesa
  category: string | null;
}

/** Como os valores aparecem: em reais ou em % do total do período. */
export type Unidade = 'valor' | 'percentual';

/**
 * Filtros escolhidos pelo usuário. Ficam no painel e valem
 * ao mesmo tempo para o gráfico e para a tabela.
 *
 * periodo pode ser:
 *  - 'AAAA-MM'       → um mês específico (ex.: '2026-12')
 *  - 'ultimos-3'     → mês atual e os dois anteriores
 *  - 'tudo'          → sem filtro de data
 *  - 'personalizado' → usa as datas "de" e "ate"
 */
export interface Filtros {
  periodo: string;
  de: string; // 'AAAA-MM-DD', só no período personalizado
  ate: string; // 'AAAA-MM-DD', só no período personalizado
  categoria: string | null; // null = todas as categorias
  unidade: Unidade;
}

/** Soma de uma categoria dentro do período (usada pelo gráfico). */
export interface TotalCategoria {
  categoria: string;
  valor: number;
  percentual: number; // de 0 a 100
}

/** Nome exibido quando a transação não tem categoria. */
export const SEM_CATEGORIA = 'Sem categoria';
