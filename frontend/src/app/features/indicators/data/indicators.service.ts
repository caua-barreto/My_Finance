// Indicadores econômicos (dólar, Selic, IPCA, IGP-M), buscados uma vez só
// e compartilhados entre o Resumo, Investimentos e a camada de IA.

import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { INDICADORES_DE_EXEMPLO, INDICADORES_FIXOS } from '../../../core/sample-mode';
import { Indicadores } from '../../../core/models';
import { API } from '../../../core/api.config';

const ROTA_INDICADORES = `${API}/indicadores`;

@Injectable({ providedIn: 'root' })
export class IndicadoresService {
  private readonly http = inject(HttpClient);

  /** null enquanto carrega ou se a API falhar. Cada campo pode vir null (fonte fora do ar). */
  readonly valores = signal<Indicadores | null>(null);

  /**
   * true quando a busca terminou, com sucesso ou não. As análises da IA esperam
   * por isso: sem esperar, a IA analisava sem indicadores e a análise nascia
   * "desatualizada" assim que eles chegavam (uma chamada paga jogada fora).
   */
  readonly pronto = signal(INDICADORES_FIXOS);

  constructor() {
    if (INDICADORES_FIXOS) {
      this.valores.set(INDICADORES_DE_EXEMPLO);
      return;
    }
    this.http.get<Indicadores>(ROTA_INDICADORES).subscribe({
      next: (resposta) => {
        this.valores.set(resposta);
        this.pronto.set(true);
      },
      error: (erro) => {
        console.error('Falha ao buscar indicadores', erro);
        this.pronto.set(true);
      },
    });
  }
}
