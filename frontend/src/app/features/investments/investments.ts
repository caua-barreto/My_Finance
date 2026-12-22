// =====================================================================
// INVESTIMENTOS
//
// Carteira: patrimônio, alocação por classe, análise da IA e lista de ativos.
// Clicar numa classe filtra a lista; clicar de novo mostra todas.
// =====================================================================

import { Component, computed, inject, signal } from '@angular/core';
import { CarteiraService, rendimentoDe } from './data/portfolio.service';
import { IndicadoresService } from '../indicators/data/indicators.service';
import { Ativo, ClasseAtivo } from '../../core/models';
import { BlocoAnalise } from '../ai/components/analysis-block/analysis-block';
import { ContextoFinanceiro, carteiraNoContexto } from '../ai/data/financial-context';
import { formatarReais } from '../transactions/data/transaction-calculations';

/** Cor de cada classe, do verde mais forte ao mais claro. */
const CORES: Record<ClasseAtivo, string> = {
  'Renda fixa': '#1f7a4d',
  'Ações': '#56b483',
  'Fundos imobiliários': '#a9dcbd',
  'ETFs': '#7fbf9c',
  'Internacional': '#0f4d30',
};

@Component({
  selector: 'app-investimentos',
  imports: [BlocoAnalise],
  styleUrl: './investments.css',
  templateUrl: './investments.html',
})
export class Investimentos {
  private readonly carteira = inject(CarteiraService);
  private readonly servicoDeIndicadores = inject(IndicadoresService);

  protected readonly formatarReais = formatarReais;
  protected readonly classeEscolhida = signal<ClasseAtivo | null>(null);

  protected readonly patrimonio = this.carteira.patrimonio;
  protected readonly investido = this.carteira.investido;
  protected readonly ganho = this.carteira.ganho;
  protected readonly rentabilidade = this.carteira.rentabilidade;
  protected readonly carregando = this.carteira.carregando;
  protected readonly erro = this.carteira.erro;

  /** Classes com a cor de cada uma. */
  protected readonly classes = computed(() =>
    this.carteira.classes().map((c) => ({ ...c, cor: CORES[c.classe] })),
  );

  /** Ativos visíveis, do maior para o menor. */
  protected readonly lista = computed(() => {
    const classe = this.classeEscolhida();
    return this.carteira
      .ativos()
      .filter((a) => !classe || a.classe === classe)
      .sort((a, b) => b.atual - a.atual);
  });

  /**
   * O que a IA analisa: a carteira inteira e os indicadores para comparar.
   * null (nada vai para a IA) enquanto a carteira carrega, se ela falhou ou
   * enquanto os indicadores não chegaram: antes a IA analisava R$ 0,00.
   */
  protected readonly contexto = computed<ContextoFinanceiro | null>(() => {
    const c = this.carteira;
    if (c.carregando() || c.erro() || !this.servicoDeIndicadores.pronto()) return null;
    return {
      periodo: 'a carteira atual',
      carteira: carteiraNoContexto(c.ativos(), c.classes(), c.patrimonio(), c.investido(), c.rentabilidade()),
      indicadores: this.servicoDeIndicadores.valores(),
    };
  });

  protected rendimento(a: Ativo): number {
    return rendimentoDe(a);
  }

  /** Linha discreta sob o nome: 'Ações · R$ 40,69 · brapi · 18/12 18:00' ou 'Renda fixa · valor aplicado'. */
  protected detalhe(a: Ativo): string {
    const partes: string[] = [a.classe];
    if (a.precoAtual != null) partes.push(formatarReais(a.precoAtual));
    if (a.fonte) partes.push(a.fonte);
    if (a.horario) {
      const d = new Date(a.horario);
      partes.push(
        d.toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' }) +
          ' ' +
          d.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' }),
      );
    }
    return partes.join(' · ');
  }

  protected tentarDeNovo(): void {
    this.carteira.carregar();
  }

  protected corDa(classe: ClasseAtivo): string {
    return CORES[classe];
  }

  protected escolher(classe: ClasseAtivo): void {
    this.classeEscolhida.update((atual) => (atual === classe ? null : classe));
  }

  /** '+12,4%' / '−3,1%' */
  protected sinal(valor: number): string {
    const texto = Math.abs(valor).toLocaleString('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 });
    return `${valor >= 0 ? '+' : '−'}${texto}%`;
  }
}
