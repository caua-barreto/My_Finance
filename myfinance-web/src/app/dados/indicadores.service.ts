// Indicadores econômicos (dólar, Selic, IPCA, IGP-M), buscados uma vez só
// e compartilhados entre o Resumo, Investimentos e a camada de IA.

import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { INDICADORES_DE_EXEMPLO, USAR_DADOS_DE_EXEMPLO } from './exemplo';
import { Indicadores } from './modelos';

const ROTA_INDICADORES = 'http://localhost:5036/api/indicadores';

@Injectable({ providedIn: 'root' })
export class IndicadoresService {
  private readonly http = inject(HttpClient);

  /** null enquanto carrega ou se a API falhar. */
  readonly valores = signal<Indicadores | null>(null);

  constructor() {
    if (USAR_DADOS_DE_EXEMPLO) {
      this.valores.set(INDICADORES_DE_EXEMPLO);
      return;
    }
    this.http.get<Indicadores>(ROTA_INDICADORES).subscribe({
      next: (resposta) => this.valores.set(resposta),
      error: (erro) => console.error('Falha ao buscar indicadores', erro),
    });
  }
}
