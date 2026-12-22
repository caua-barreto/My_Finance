// =====================================================================
// PROPOSAL CARD (cartão de proposta)
//
// O QUE FAZ: mostra uma mudança sugerida pela IA no chat
//            ("Adicionar despesa: iFood ..."). Nada é gravado até a pessoa
//            clicar em Confirmar.
// USADO POR: analysis-block
// =====================================================================

import { Component, computed, input, output } from '@angular/core';
import { describeProposal } from '../../data/proposal-description';
import { ChatProposal, PROPOSAL_ACTION, PROPOSAL_STATE } from '../../models/proposal.model';

@Component({
  selector: 'app-cartao-proposta',
  templateUrl: './proposal-card.html',
  styleUrl: './proposal-card.css',
})
export class ProposalCard {
  readonly proposal = input.required<ChatProposal>();
  /** true enquanto a gravação está em andamento. */
  readonly busy = input(false);

  readonly confirm = output<void>();
  readonly discard = output<void>();

  /** Constante disponível no template. */
  protected readonly STATE = PROPOSAL_STATE;

  protected readonly description = computed(() => describeProposal(this.proposal()));
  protected readonly isDangerous = computed(() => this.proposal().action === PROPOSAL_ACTION.delete);
}
