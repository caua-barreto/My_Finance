import { Indicators } from '../models/indicators.model';
import { IndicatorsDto } from './indicators.dto';

export function toIndicators(dto: IndicatorsDto): Indicators {
  return { dollar: dto.dolar, selic: dto.selic, ipca: dto.ipca, igpm: dto.igpm };
}

export function toIndicatorsDto(indicators: Indicators): IndicatorsDto {
  return { dolar: indicators.dollar, selic: indicators.selic, ipca: indicators.ipca, igpm: indicators.igpm };
}
