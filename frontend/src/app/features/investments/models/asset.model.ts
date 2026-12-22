// =====================================================================
// ASSET MODEL (modelo de ativo)
//
// LEGENDA:
//   asset      = um investimento da carteira (ação, fundo, CDB...)
//   assetClass = o grupo dele. Os nomes ficam em português porque aparecem
//                na tela e são os mesmos que a API devolve.
// =====================================================================

export type AssetClass = 'Renda fixa' | 'Ações' | 'Fundos imobiliários' | 'ETFs' | 'Internacional';

export const ASSET_CLASSES: AssetClass[] = ['Renda fixa', 'Ações', 'Fundos imobiliários', 'ETFs', 'Internacional'];

/** Um ativo da carteira. */
export interface Asset {
  name: string;
  assetClass: AssetClass;
  invested: number;
  currentValue: number;
  /** Os campos abaixo vêm de GET /api/carteira; os dados de exemplo não têm. */
  ticker?: string | null;
  currentPrice?: number | null;
  /** brapi, yahoo, 'valor aplicado' ou 'sem cotação'. */
  source?: string;
  /** Horário da cotação (ISO). */
  quotedAt?: string | null;
  /** true quando o preço não é o atual (fontes fora do ar). */
  isStale?: boolean;
}

/** Quanto cada classe pesa na carteira. */
export interface AssetClassTotal {
  assetClass: AssetClass;
  amount: number;
  percentage: number; // de 0 a 100
}

/** Rentabilidade de um ativo, em %. */
export function assetReturn(asset: Asset): number {
  return asset.invested ? ((asset.currentValue - asset.invested) / asset.invested) * 100 : 0;
}
