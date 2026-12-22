// =====================================================================
// DATE UTILS (datas)
//
// Funções puras de data usadas por mais de uma feature.
//
// LEGENDA:
//   chave do mês = texto 'AAAA-MM' (ex.: '2026-12'). Como texto, os meses
//                  já ficam na ordem certa e são fáceis de comparar.
// =====================================================================

export const MONTH_NAMES = ['jan', 'fev', 'mar', 'abr', 'mai', 'jun', 'jul', 'ago', 'set', 'out', 'nov', 'dez'];

/** Data → chave do mês no formato 'AAAA-MM'. */
export function monthKey(date: Date): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}`;
}

/** Soma (ou subtrai) meses de uma chave 'AAAA-MM'. Ex.: ('2026-01', -1) → '2025-12'. */
export function shiftMonth(key: string, months: number): string {
  const [year, month] = key.split('-').map(Number);
  return monthKey(new Date(year, month - 1 + months, 1));
}

/** Chave 'AAAA-MM' daqui a n meses. */
export function monthKeyFromNow(months: number, today = new Date()): string {
  return monthKey(new Date(today.getFullYear(), today.getMonth() + months, 1));
}

/** Chave 'AAAA-MM' → nome curto, ex.: '2026-12' vira 'dez/26'. */
export function monthLabel(key: string): string {
  const [year, month] = key.split('-');
  return `${MONTH_NAMES[Number(month) - 1]}/${year.slice(2)}`;
}

/** Data ISO → 'DD/MM/AAAA'; vazio quando não há data. */
export function formatDate(iso: string | null | undefined): string {
  if (!iso) return '';
  const [year, month, day] = iso.slice(0, 10).split('-');
  return `${day}/${month}/${year}`;
}
