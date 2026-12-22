import { StorageCodec } from '../../../core/persisted-signal';
import { mapValues } from '../../../shared/object.utils';
import { toChatProposal, toChatProposalDto, toProposal } from '../../proposals/data/proposal.mapper';
import { Section } from '../models/analysis.model';
import { ChatMessage, ChatReply } from '../models/chat.model';
import { ChatHistoryItemDto, ChatMessageDto, ChatReplyDto } from './chat.dto';

export type Conversations = Partial<Record<Section, ChatMessage[]>>;

export function toChatReply(dto: ChatReplyDto): ChatReply {
  return { text: dto.texto ?? '', proposals: (dto.propostas ?? []).map(toProposal) };
}

/** Só autor e texto vão para o modelo; os cartões ficam no navegador. */
export function toHistoryItemDto(message: ChatMessage): ChatHistoryItemDto {
  return { autor: message.author, texto: message.text, em: message.at };
}

function toChatMessage(dto: ChatMessageDto): ChatMessage {
  return { author: dto.autor, text: dto.texto, at: dto.em, proposals: dto.propostas?.map(toChatProposal) };
}

function toChatMessageDto(message: ChatMessage): ChatMessageDto {
  return { ...toHistoryItemDto(message), propostas: message.proposals?.map(toChatProposalDto) };
}

/** Conversas salvas em 'myfinance:conversas'. */
export const conversationsCodec: StorageCodec<Conversations, Partial<Record<Section, ChatMessageDto[]>>> = {
  fromStorage: (stored) => mapValues(stored, (messages) => messages.map(toChatMessage)),
  toStorage: (conversations) => mapValues(conversations, (messages) => messages.map(toChatMessageDto)),
};
