// =====================================================================
// GOAL MAPPER (conversão de metas)
//
// Metas vivem só no navegador. Este arquivo converte entre o formato
// salvo (GoalDto, em português) e o modelo do código (Goal, em inglês).
// =====================================================================

import { StorageCodec } from '../../../core/persisted-signal';
import { Goal } from '../models/goal.model';
import { GoalDto } from './goal.dto';

function toGoal(dto: GoalDto): Goal {
  return {
    id: dto.id,
    name: dto.nome,
    target: dto.alvo,
    saved: dto.guardado,
    deadline: dto.prazo,
    source: dto.origem,
  };
}

function toGoalDto(goal: Goal): GoalDto {
  return {
    id: goal.id,
    nome: goal.name,
    alvo: goal.target,
    guardado: goal.saved,
    prazo: goal.deadline,
    origem: goal.source,
  };
}

export const goalsCodec: StorageCodec<Goal[], GoalDto[]> = {
  fromStorage: (stored) => stored.map(toGoal),
  toStorage: (goals) => goals.map(toGoalDto),
};
