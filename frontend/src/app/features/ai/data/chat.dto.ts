import type { ChatProposalDto, ProposalDto } from '../../proposals/data/proposal.dto';
import type { MessageAuthor } from '../models/chat.model';

/** Mensagem como vai no "historico" do pedido. */
export interface ChatHistoryItemDto {
  autor: MessageAuthor;
  texto: string;
  em: string;
}

/** Mensagem como fica salva em 'myfinance:conversas' (com os cartões). */
export interface ChatMessageDto extends ChatHistoryItemDto {
  propostas?: ChatProposalDto[];
}

/** Resposta de POST /api/ia/conversa. */
export interface ChatReplyDto {
  texto?: string;
  propostas?: ProposalDto[];
}
