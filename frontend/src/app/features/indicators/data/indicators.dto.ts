/** Resposta de GET /api/indicadores (e o mesmo trecho dentro do contexto da IA). */
export interface IndicatorsDto {
  dolar: number | null;
  selic: number | null;
  ipca: number | null;
  igpm: number | null;
}
