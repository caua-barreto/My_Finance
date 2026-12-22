import { Asset } from '../models/asset.model';

/** Carteira de exemplo (valores fictícios, não são cotações reais). */
export const SAMPLE_ASSETS: Asset[] = [
  { name: 'Tesouro Selic 2029', assetClass: 'Renda fixa', invested: 18000, currentValue: 19840 },
  { name: 'CDB 110% CDI', assetClass: 'Renda fixa', invested: 10000, currentValue: 10920 },
  { name: 'Tesouro IPCA+ 2035', assetClass: 'Renda fixa', invested: 6000, currentValue: 6410 },
  { name: 'ITSA4', assetClass: 'Ações', invested: 4200, currentValue: 4785 },
  { name: 'WEGE3', assetClass: 'Ações', invested: 3800, currentValue: 3620 },
  { name: 'BBAS3', assetClass: 'Ações', invested: 2500, currentValue: 2910 },
  { name: 'HGLG11', assetClass: 'Fundos imobiliários', invested: 3200, currentValue: 3345 },
  { name: 'MXRF11', assetClass: 'Fundos imobiliários', invested: 2000, currentValue: 1960 },
  { name: 'IVVB11', assetClass: 'Internacional', invested: 5000, currentValue: 5890 },
];
