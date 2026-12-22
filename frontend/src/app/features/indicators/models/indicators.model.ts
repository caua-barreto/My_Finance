/** Indicadores econômicos. Cada um pode ser null (fonte fora do ar). */
export interface Indicators {
  dollar: number | null;
  selic: number | null;
  /** IPCA acumulado em 12 meses (%). */
  ipca: number | null;
  /** IGP-M acumulado em 12 meses (%). */
  igpm: number | null;
}
