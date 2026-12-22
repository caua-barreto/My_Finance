import { persistedSignal, readSaved } from './persisted-signal';

describe('persistedSignal', () => {
  beforeEach(() => localStorage.clear());

  it('começa com o valor inicial quando não há nada salvo', () => {
    const list = persistedSignal('teste', [1, 2]);
    expect(list()).toEqual([1, 2]);
  });

  it('grava no localStorage a cada set e update', () => {
    const list = persistedSignal('teste', [1]);
    list.set([5]);
    expect(readSaved('teste', [])).toEqual([5]);

    list.update((current) => [...current, 6]);
    expect(readSaved('teste', [])).toEqual([5, 6]);
  });

  it('lê de volta o valor salvo ao ser criado de novo', () => {
    persistedSignal('teste', 'a').set('b');
    expect(persistedSignal('teste', 'a')()).toBe('b');
  });

  it('ignora JSON corrompido e usa o inicial', () => {
    localStorage.setItem('myfinance:teste', '{quebrado');
    expect(persistedSignal('teste', 42)()).toBe(42);
  });
});
