import { ASSET_CLASSES, Asset, AssetClass } from '../models/asset.model';
import { PortfolioItemDto } from './portfolio.dto';

/** Converte o item da API no Asset usado pelas telas. Classe desconhecida vira Ações. */
export function toAsset(dto: PortfolioItemDto): Asset {
  const isKnownClass = (ASSET_CLASSES as string[]).includes(dto.classe);
  return {
    name: dto.nome,
    assetClass: isKnownClass ? (dto.classe as AssetClass) : 'Ações',
    invested: dto.investido,
    currentValue: dto.atual,
    ticker: dto.ticker,
    currentPrice: dto.precoAtual,
    source: dto.fonte,
    quotedAt: dto.horario,
    isStale: dto.desatualizada,
  };
}
