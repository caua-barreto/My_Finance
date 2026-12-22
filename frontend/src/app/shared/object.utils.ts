/** Aplica uma conversão a cada valor de um objeto e mantém as chaves e a ordem delas. */
export function mapValues<K extends string, A, B>(record: Partial<Record<K, A>>, convert: (value: A) => B): Partial<Record<K, B>> {
  return Object.fromEntries(
    Object.entries(record).map(([key, value]) => [key, convert(value as A)]),
  ) as Partial<Record<K, B>>;
}
