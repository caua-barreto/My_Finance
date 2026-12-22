import { lerSalvo, signalPersistido } from './persisted-signal';

describe('signalPersistido', () => {
  beforeEach(() => localStorage.clear());

  it('começa com o valor inicial quando não há nada salvo', () => {
    const lista = signalPersistido('teste', [1, 2]);
    expect(lista()).toEqual([1, 2]);
  });

  it('grava no localStorage a cada set e update', () => {
    const lista = signalPersistido('teste', [1]);
    lista.set([5]);
    expect(lerSalvo('teste', [])).toEqual([5]);

    lista.update((atual) => [...atual, 6]);
    expect(lerSalvo('teste', [])).toEqual([5, 6]);
  });

  it('lê de volta o valor salvo ao ser criado de novo', () => {
    signalPersistido('teste', 'a').set('b');
    expect(signalPersistido('teste', 'a')()).toBe('b');
  });

  it('ignora JSON corrompido e usa o inicial', () => {
    localStorage.setItem('myfinance:teste', '{quebrado');
    expect(signalPersistido('teste', 42)()).toBe(42);
  });
});
