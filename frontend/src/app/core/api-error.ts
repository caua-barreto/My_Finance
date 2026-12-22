// =====================================================================
// API ERROR (mensagens de erro da API)
//
// O QUE FAZ: transforma uma falha de HTTP no texto que aparece na tela.
//
// FORMATOS QUE A API DEVOLVE:
//   { mensagem }                      → erro comum
//   { erros: [{ indice, mensagem }] } → uma ou mais propostas do lote inválidas
//   status 0                          → a API nem respondeu
// =====================================================================

interface ApiFailure {
  status?: number;
  error?: { mensagem?: unknown; erros?: { mensagem?: unknown }[] };
}

const API_UNREACHABLE = 'Não foi possível falar com a API. Verifique se ela está rodando.';

/** A mensagem pronta que a API mandou, ou o texto padrão. */
export function apiErrorMessage(failure: unknown, fallback: string): string {
  const response = failure as ApiFailure | null;
  if (response?.status === 0) return API_UNREACHABLE;
  const message = response?.error?.mensagem;
  return typeof message === 'string' && message ? message : fallback;
}

/** Igual à anterior, mas prefere o erro da primeira proposta inválida do lote. */
export function batchErrorMessage(failure: unknown, fallback: string): string {
  const response = failure as ApiFailure | null;
  const first = response?.error?.erros?.[0]?.mensagem;
  if (response?.status !== 0 && typeof first === 'string' && first) return first;
  return apiErrorMessage(failure, fallback);
}
