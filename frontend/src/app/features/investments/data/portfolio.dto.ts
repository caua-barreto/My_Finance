/** Um item de GET /api/carteira (só os campos que as telas usam). */
export interface PortfolioItemDto {
  id: number;
  nome: string;
  ticker: string | null;
  classe: string;
  investido: number;
  precoAtual: number | null;
  atual: number;
  fonte: string;
  horario: string | null;
  desatualizada: boolean;
}
