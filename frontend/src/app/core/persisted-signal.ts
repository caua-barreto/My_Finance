// =====================================================================
// PERSISTED SIGNAL (signal que se salva sozinho)
//
// O QUE FAZ: funciona como um signal comum, mas cada set/update também
//            grava o valor no localStorage. Ao abrir o app de novo, o
//            valor salvo é lido de volta.
//
// USO:
//   readonly profile = persistedSignal('perfil', '');
//   readonly goals   = persistedSignal('metas', sampleGoals(), goalsCodec);
//
// FLUXO (com codec):
//   localStorage (campos em português) ─► fromStorage ─► signal (em inglês)
//   localStorage (campos em português) ◄── toStorage ◄── set / update
//
// LEGENDA:
//   codec = par de conversões. Existe porque as pessoas já têm dados
//           salvos com nomes em português: mudar esses nomes apagaria
//           as metas e as conversas delas.
// =====================================================================

import { WritableSignal, signal } from '@angular/core';

const PREFIX = 'myfinance:';

/** Converte entre o formato salvo no navegador e o modelo usado no código. */
export interface StorageCodec<Model, Stored> {
  fromStorage(stored: Stored): Model;
  toStorage(model: Model): Stored;
}

/** Para valores simples (textos, listas de textos): salva do jeito que está. */
const identityCodec: StorageCodec<unknown, unknown> = {
  fromStorage: (stored) => stored,
  toStorage: (model) => model,
};

/** Lê um valor salvo; se não existir ou estiver corrompido, devolve o inicial. */
export function readSaved<T>(key: string, initial: T, codec = identityCodec as StorageCodec<T, unknown>): T {
  try {
    const text = globalThis.localStorage?.getItem(PREFIX + key);
    return text === null || text === undefined ? initial : codec.fromStorage(JSON.parse(text));
  } catch {
    return initial;
  }
}

/** Grava um valor; falhas (modo privado, cota cheia) são ignoradas. */
function save(key: string, value: unknown): void {
  try {
    globalThis.localStorage?.setItem(PREFIX + key, JSON.stringify(value));
  } catch {
    // sem armazenamento disponível: o app continua funcionando só em memória
  }
}

/** Signal que se salva sozinho no localStorage a cada mudança. */
export function persistedSignal<T>(key: string, initial: T, codec = identityCodec as StorageCodec<T, any>): WritableSignal<T> {
  const state = signal<T>(readSaved(key, initial, codec));
  const setInMemory = state.set.bind(state);

  state.set = (value: T) => {
    setInMemory(value);
    save(key, codec.toStorage(value));
  };
  state.update = (change: (current: T) => T) => state.set(change(state()));

  return state;
}
