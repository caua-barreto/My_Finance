// =====================================================================
// PORTFOLIO SERVICE (serviço da carteira)
//
// O QUE FAZ: guarda os ativos e calcula os totais da carteira.
// USADO POR: investments, overview e proposals (recarrega ao confirmar
//            uma mudança em investimento).
//
// De onde vêm os dados: GET /api/carteira, que junta o banco com as
// cotações (brapi e Yahoo). Com USE_SAMPLE_PORTFOLIO = true, usa os
// dados de portfolio.sample.ts.
//
// LEGENDA:
//   netWorth         = patrimônio: quanto a carteira vale hoje
//   invested         = quanto foi aplicado
//   returnPercentage = rentabilidade: ganho sobre o aplicado, em %
// =====================================================================

import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { API_URL } from '../../../core/api.config';
import { USE_SAMPLE_PORTFOLIO } from '../../../core/sample-mode';
import { Asset, AssetClass, AssetClassTotal } from '../models/asset.model';
import { PortfolioItemDto } from './portfolio.dto';
import { toAsset } from './portfolio.mapper';
import { SAMPLE_ASSETS } from './portfolio.sample';

const PORTFOLIO_URL = `${API_URL}/carteira`;

@Injectable({ providedIn: 'root' })
export class PortfolioService {
  private readonly http = inject(HttpClient);

  readonly assets = signal<Asset[]>(USE_SAMPLE_PORTFOLIO ? SAMPLE_ASSETS : []);
  readonly loading = signal(!USE_SAMPLE_PORTFOLIO);
  /** Mensagem pronta para a tela, ou null. */
  readonly error = signal<string | null>(null);

  readonly netWorth = computed(() => this.assets().reduce((sum, asset) => sum + asset.currentValue, 0));
  readonly invested = computed(() => this.assets().reduce((sum, asset) => sum + asset.invested, 0));
  readonly gain = computed(() => this.netWorth() - this.invested());
  readonly returnPercentage = computed(() =>
    this.invested() ? (this.gain() / this.invested()) * 100 : 0,
  );

  /** Total por classe, da maior para a menor. */
  readonly classes = computed<AssetClassTotal[]>(() => {
    const sums = new Map<AssetClass, number>();
    for (const asset of this.assets()) {
      sums.set(asset.assetClass, (sums.get(asset.assetClass) ?? 0) + asset.currentValue);
    }
    const total = this.netWorth();
    return [...sums]
      .map(([assetClass, amount]) => ({ assetClass, amount, percentage: total ? (amount / total) * 100 : 0 }))
      .sort((a, b) => b.amount - a.amount);
  });

  constructor() {
    if (!USE_SAMPLE_PORTFOLIO) this.load();
  }

  /** Busca a carteira com as cotações do momento (o backend guarda cada preço por 30 min). */
  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.http.get<PortfolioItemDto[]>(PORTFOLIO_URL).subscribe({
      next: (items) => {
        this.assets.set(items.map(toAsset));
        this.loading.set(false);
      },
      error: (failure: HttpErrorResponse) => {
        this.error.set(
          failure.status === 0
            ? 'Não foi possível falar com a API. Confira se o backend está rodando.'
            : 'Não foi possível carregar a carteira agora.',
        );
        this.loading.set(false);
      },
    });
  }
}
