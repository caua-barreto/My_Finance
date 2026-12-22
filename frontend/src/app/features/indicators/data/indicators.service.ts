// =====================================================================
// INDICATORS SERVICE (serviço de indicadores)
//
// O QUE FAZ: busca dólar, Selic, IPCA e IGP-M uma vez só e compartilha.
// USADO POR: overview, investments e a camada de IA.
// =====================================================================

import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { API_URL } from '../../../core/api.config';
import { USE_SAMPLE_INDICATORS } from '../../../core/sample-mode';
import { Indicators } from '../models/indicators.model';
import { IndicatorsDto } from './indicators.dto';
import { toIndicators } from './indicators.mapper';
import { SAMPLE_INDICATORS } from './indicators.sample';

const INDICATORS_URL = `${API_URL}/indicadores`;

@Injectable({ providedIn: 'root' })
export class IndicatorsService {
  private readonly http = inject(HttpClient);

  /** null enquanto carrega ou se a API falhar. Cada campo pode vir null (fonte fora do ar). */
  readonly values = signal<Indicators | null>(null);

  /**
   * true quando a busca terminou, com sucesso ou não. As análises da IA esperam
   * por isso: sem esperar, a IA analisava sem indicadores e a análise nascia
   * "desatualizada" assim que eles chegavam (uma chamada paga jogada fora).
   */
  readonly ready = signal(USE_SAMPLE_INDICATORS);

  constructor() {
    if (USE_SAMPLE_INDICATORS) {
      this.values.set(SAMPLE_INDICATORS);
      return;
    }
    this.http.get<IndicatorsDto>(INDICATORS_URL).subscribe({
      next: (response) => {
        this.values.set(toIndicators(response));
        this.ready.set(true);
      },
      error: (error) => {
        console.error('Falha ao buscar indicadores', error);
        this.ready.set(true);
      },
    });
  }
}
