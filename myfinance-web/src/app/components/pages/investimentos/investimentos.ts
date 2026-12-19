// =====================================================================
// INVESTIMENTOS
//
// Carteira: patrimônio, alocação por classe, análise da IA e lista de ativos.
// Clicar numa classe filtra a lista; clicar de novo mostra todas.
// =====================================================================

import { Component, computed, inject, signal } from '@angular/core';
import { CarteiraService, rendimentoDe } from '../../../dados/carteira.service';
import { IndicadoresService } from '../../../dados/indicadores.service';
import { Ativo, ClasseAtivo } from '../../../dados/modelos';
import { BlocoAnalise } from '../../../ia/bloco-analise/bloco-analise';
import { ContextoFinanceiro, carteiraNoContexto } from '../../../ia/contexto';
import { formatarReais } from '../../transacoes/transacoes.calculos';

/** Cor de cada classe, do verde mais forte ao mais claro. */
const CORES: Record<ClasseAtivo, string> = {
  'Renda fixa': '#1f7a4d',
  'Ações': '#56b483',
  'Fundos imobiliários': '#a9dcbd',
  'Internacional': '#0f4d30',
};

@Component({
  selector: 'app-investimentos',
  imports: [BlocoAnalise],
  styleUrl: './investimentos.css',
  templateUrl: './investimentos.html',
})
export class Investimentos {
  private readonly carteira = inject(CarteiraService);
  private readonly indicadores = inject(IndicadoresService).valores;

  protected readonly formatarReais = formatarReais;
  protected readonly classeEscolhida = signal<ClasseAtivo | null>(null);

  protected readonly patrimonio = this.carteira.patrimonio;
  protected readonly investido = this.carteira.investido;
  protected readonly ganho = this.carteira.ganho;
  protected readonly rentabilidade = this.carteira.rentabilidade;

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

  /** O que a IA analisa: a carteira inteira e a Selic para comparar. */
  protected readonly contexto = computed<ContextoFinanceiro>(() => {
    const c = this.carteira;
    return {
      periodo: 'a carteira atual',
      carteira: carteiraNoContexto(c.ativos(), c.classes(), c.patrimonio(), c.investido(), c.rentabilidade()),
      indicadores: this.indicadores(),
    };
  });

  protected rendimento(a: Ativo): number {
    return rendimentoDe(a);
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
