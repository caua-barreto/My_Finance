// =====================================================================
// GOALS SERVICE (serviço de metas)
//
// O QUE FAZ: guarda as metas e o "Sobre você" do usuário no navegador
//            (não há rota na API para eles).
// USADO POR: goals (tela), overview e a camada de IA, que lê os dois
//            para analisar e sugerir metas.
// =====================================================================

import { Injectable, computed } from '@angular/core';
import { persistedSignal } from '../../../core/persisted-signal';
import { Goal } from '../models/goal.model';
import { goalsCodec } from './goal.mapper';
import { sampleGoals } from './goals.sample';

export type NewGoal = Omit<Goal, 'id' | 'saved'> & { saved?: number };

@Injectable({ providedIn: 'root' })
export class GoalsService {
  readonly goals = persistedSignal<Goal[]>('metas', sampleGoals(), goalsCodec);

  /** Texto livre: momento de vida, objetivos gerais. Vai junto para a IA. */
  readonly profile = persistedSignal<string>('perfil', '');

  readonly totalSaved = computed(() => this.goals().reduce((sum, goal) => sum + goal.saved, 0));
  readonly totalTarget = computed(() => this.goals().reduce((sum, goal) => sum + goal.target, 0));

  create(newGoal: NewGoal): void {
    this.goals.update((list) => [...list, { saved: 0, ...newGoal, id: Date.now() }]);
  }

  remove(id: number): void {
    this.goals.update((list) => list.filter((goal) => goal.id !== id));
  }

  addSavings(id: number, amount: number): void {
    if (!(amount > 0)) return;
    this.goals.update((list) =>
      list.map((goal) => (goal.id === id ? { ...goal, saved: goal.saved + amount } : goal)),
    );
  }
}
