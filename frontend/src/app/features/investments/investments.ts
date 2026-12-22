// =====================================================================
// INVESTMENTS PAGE (aba Investimentos)
//
// O QUE FAZ: patrimônio, alocação por classe, análise da IA e lista de
//            ativos. Clicar numa classe filtra a lista; clicar de novo
//            mostra todas.
// =====================================================================

import { Component, computed, inject, signal } from '@angular/core';
import { formatCurrency } from '../../shared/currency.utils';
import { AnalysisBlock } from '../ai/components/analysis-block/analysis-block';
import { summarizePortfolio } from '../ai/data/financial-context';
import { FinancialContext } from '../ai/models/financial-context.model';
import { IndicatorsService } from '../indicators/data/indicators.service';
import { PortfolioService } from './data/portfolio.service';
import { Asset, AssetClass, assetReturn } from './models/asset.model';

/** Cor de cada classe, do verde mais forte ao mais claro. */
const CLASS_COLORS: Record<AssetClass, string> = {
  'Renda fixa': '#1f7a4d',
  'Ações': '#56b483',
  'Fundos imobiliários': '#a9dcbd',
  'ETFs': '#7fbf9c',
  'Internacional': '#0f4d30',
};

@Component({
  selector: 'app-investimentos',
  imports: [AnalysisBlock],
  styleUrl: './investments.css',
  templateUrl: './investments.html',
})
export class Investments {
  private readonly portfolio = inject(PortfolioService);
  private readonly indicatorsService = inject(IndicatorsService);

  protected readonly formatCurrency = formatCurrency;
  protected readonly selectedClass = signal<AssetClass | null>(null);

  protected readonly netWorth = this.portfolio.netWorth;
  protected readonly invested = this.portfolio.invested;
  protected readonly gain = this.portfolio.gain;
  protected readonly returnPercentage = this.portfolio.returnPercentage;
  protected readonly loading = this.portfolio.loading;
  protected readonly error = this.portfolio.error;

  /** Classes com a cor de cada uma. */
  protected readonly classes = computed(() =>
    this.portfolio.classes().map((c) => ({ ...c, color: CLASS_COLORS[c.assetClass] })),
  );

  /** Ativos visíveis, do maior para o menor. */
  protected readonly visibleAssets = computed(() => {
    const assetClass = this.selectedClass();
    return this.portfolio
      .assets()
      .filter((a) => !assetClass || a.assetClass === assetClass)
      .sort((a, b) => b.currentValue - a.currentValue);
  });

  /**
   * O que a IA analisa: a carteira inteira e os indicadores para comparar.
   * null (nada vai para a IA) enquanto a carteira carrega, se ela falhou ou
   * enquanto os indicadores não chegaram: antes a IA analisava R$ 0,00.
   */
  protected readonly context = computed<FinancialContext | null>(() => {
    const c = this.portfolio;
    if (c.loading() || c.error() || !this.indicatorsService.ready()) return null;
    return {
      period: 'a carteira atual',
      portfolio: summarizePortfolio(c.assets(), c.classes(), c.netWorth(), c.invested(), c.returnPercentage()),
      indicators: this.indicatorsService.values(),
    };
  });

  protected returnOf(a: Asset): number {
    return assetReturn(a);
  }

  /** Linha discreta sob o nome: 'Ações · R$ 40,69 · brapi · 18/12 18:00' ou 'Renda fixa · valor aplicado'. */
  protected detail(a: Asset): string {
    const parts: string[] = [a.assetClass];
    if (a.currentPrice != null) parts.push(formatCurrency(a.currentPrice));
    if (a.source) parts.push(a.source);
    if (a.quotedAt) {
      const d = new Date(a.quotedAt);
      parts.push(
        d.toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' }) +
          ' ' +
          d.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' }),
      );
    }
    return parts.join(' · ');
  }

  protected retry(): void {
    this.portfolio.load();
  }

  protected colorOf(assetClass: AssetClass): string {
    return CLASS_COLORS[assetClass];
  }

  protected toggleClass(assetClass: AssetClass): void {
    this.selectedClass.update((current) => (current === assetClass ? null : assetClass));
  }

  /** '+12,4%' / '−3,1%' */
  protected formatSigned(value: number): string {
    const text = Math.abs(value).toLocaleString('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 });
    return `${value >= 0 ? '+' : '−'}${text}%`;
  }
}
