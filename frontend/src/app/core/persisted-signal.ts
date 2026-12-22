// =====================================================================
// ARMAZENAMENTO NO NAVEGADOR
//
// signalPersistido funciona como um signal comum, mas cada set/update
// também grava o valor no localStorage. Ao abrir o app de novo, o valor
// salvo é lido de volta.
//
// Uso:  readonly metas = signalPersistido<Meta[]>('metas', []);
// =====================================================================

import { WritableSignal, signal } from '@angular/core';

const PREFIXO = 'myfinance:';

/** Lê um valor salvo; se não existir ou estiver corrompido, devolve o inicial. */
export function lerSalvo<T>(chave: string, inicial: T): T {
  try {
    const texto = globalThis.localStorage?.getItem(PREFIXO + chave);
    return texto === null || texto === undefined ? inicial : (JSON.parse(texto) as T);
  } catch {
    return inicial;
  }
}

/** Grava um valor; falhas (modo privado, cota cheia) são ignoradas. */
export function gravar<T>(chave: string, valor: T): void {
  try {
    globalThis.localStorage?.setItem(PREFIXO + chave, JSON.stringify(valor));
  } catch {
    // sem armazenamento disponível: o app continua funcionando só em memória
  }
}

/** Signal que se salva sozinho no localStorage a cada mudança. */
export function signalPersistido<T>(chave: string, inicial: T): WritableSignal<T> {
  const estado = signal<T>(lerSalvo(chave, inicial));
  const definir = estado.set.bind(estado);

  estado.set = (valor: T) => {
    definir(valor);
    gravar(chave, valor);
  };
  estado.update = (alterar: (atual: T) => T) => estado.set(alterar(estado()));

  return estado;
}
