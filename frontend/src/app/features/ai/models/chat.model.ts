import type { ChatProposal, Proposal } from '../../proposals/models/proposal.model';

/** Quem escreveu a mensagem. Os valores são os da API e das conversas já salvas. */
export const MESSAGE_AUTHOR = { user: 'voce', ai: 'ia' } as const;
export type MessageAuthor = (typeof MESSAGE_AUTHOR)[keyof typeof MESSAGE_AUTHOR];

/** Uma mensagem do chat. */
export interface ChatMessage {
  author: MessageAuthor;
  text: string;
  at: string; // ISO
  /** Mudanças que a IA propôs nesta resposta; cada uma vira um cartão. */
  proposals?: ChatProposal[];
}

/** Resposta da IA a uma pergunta. */
export interface ChatReply {
  text: string;
  proposals: Proposal[];
}
