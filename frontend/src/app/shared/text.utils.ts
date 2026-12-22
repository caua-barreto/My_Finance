/** Tira acentos e deixa minúsculo, para a busca achar "agua" em "Água". */
export function normalizeText(text: string): string {
  return text.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase().trim();
}
