/** Uma meta como fica salva no localStorage (chave 'myfinance:metas'). */
export interface GoalDto {
  id: number;
  nome: string;
  alvo: number;
  guardado: number;
  prazo: string;
  origem: 'manual' | 'ia';
}
