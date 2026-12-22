// Metas e o "Sobre você" do usuário, salvos no navegador.
// A camada de IA lê os dois para analisar e sugerir metas.

import { Injectable, computed } from '@angular/core';
import { signalPersistido } from '../../../core/persisted-signal';
import { metasDeExemplo } from '../../../core/sample-mode';
import { Meta } from '../../../core/models';

export type NovaMeta = Omit<Meta, 'id' | 'guardado'> & { guardado?: number };

@Injectable({ providedIn: 'root' })
export class MetasService {
  readonly metas = signalPersistido<Meta[]>('metas', metasDeExemplo());

  /** Texto livre: momento de vida, objetivos gerais. Vai junto para a IA. */
  readonly perfil = signalPersistido<string>('perfil', '');

  readonly totalGuardado = computed(() => this.metas().reduce((s, m) => s + m.guardado, 0));
  readonly totalAlvo = computed(() => this.metas().reduce((s, m) => s + m.alvo, 0));

  criar(nova: NovaMeta): void {
    this.metas.update((lista) => [...lista, { guardado: 0, ...nova, id: Date.now() }]);
  }

  remover(id: number): void {
    this.metas.update((lista) => lista.filter((m) => m.id !== id));
  }

  guardar(id: number, valor: number): void {
    if (!(valor > 0)) return;
    this.metas.update((lista) =>
      lista.map((m) => (m.id === id ? { ...m, guardado: m.guardado + valor } : m)),
    );
  }
}
