// Dinheiro no padrão brasileiro. O Intl é nativo do navegador: formata sem
// configurar nada no Angular.

const BRL = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });

/** 1234.5 → 'R$ 1.234,50' */
export function formatCurrency(amount: number): string {
  return BRL.format(amount);
}
