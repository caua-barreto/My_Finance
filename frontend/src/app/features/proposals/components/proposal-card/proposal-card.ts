// =====================================================================
// CARTÃO DE PROPOSTA
//
// Uma mudança sugerida pela IA no chat ("Adicionar despesa: iFood ...").
// Nada é gravado até a pessoa clicar em Confirmar.
// =====================================================================

import { Component, computed, input, output } from '@angular/core';
import { descreverProposta } from '../../data/proposals.service';
import { PropostaNoChat } from '../../../ai/models/ai.model';

@Component({
  selector: 'app-cartao-proposta',
  templateUrl: './proposal-card.html',
  styleUrl: './proposal-card.css',
})
export class CartaoProposta {
  readonly proposta = input.required<PropostaNoChat>();
  /** true enquanto a gravação está em andamento. */
  readonly ocupado = input(false);

  readonly confirmar = output<void>();
  readonly descartar = output<void>();

  protected readonly descricao = computed(() => descreverProposta(this.proposta()));
  protected readonly perigosa = computed(() => this.proposta().acao === 'excluir');
}
