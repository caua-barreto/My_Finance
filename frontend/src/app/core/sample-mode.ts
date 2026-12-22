// =====================================================================
// SAMPLE MODE (modo de exemplo)
//
// O QUE FAZ: escolhe, para cada parte do app, entre a API e os dados de
//            exemplo. true = dados de exemplo; false = API de verdade.
// USADO POR: os serviços em features/*/data
//
// LEGENDA: os dados ficam em cada feature, nos arquivos *.sample.ts.
// =====================================================================

/** Transações de exemplo em vez de GET/POST /api/transactions. */
export const USE_SAMPLE_TRANSACTIONS = false;

/** Indicadores de exemplo em vez de GET /api/indicadores. */
export const USE_SAMPLE_INDICATORS = false;

/** Carteira de exemplo em vez de GET /api/carteira (que busca as cotações na brapi e no Yahoo). */
export const USE_SAMPLE_PORTFOLIO = false;

/**
 * Com true, as análises e o chat vêm de features/ai/data/simulated-ai.ts, sem chamar nenhum modelo.
 * Com false, vêm do backend (/api/ia), que usa o DeepSeek.
 */
export const USE_SIMULATED_AI = false;
