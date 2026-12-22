// =====================================================================
// Refaz os prints de docs/img/ com dados fictícios.
//
//   cd scripts/demo && npm install && npm run prints
//
// Sobe o ambiente de demonstração (comum.mjs), tira os prints no Chromium
// do sistema (variável CHROMIUM para usar outro) e encerra tudo no fim.
// =====================================================================

import { join } from 'node:path';
import { chromium } from 'playwright-core';
import { CHROMIUM, RAIZ, SITE, assentar, iniciarDemo } from './comum.mjs';

const PASTA = join(RAIZ, 'docs', 'img');
const OFX = join(RAIZ, 'docs', 'demo', 'extrato-demo.ofx');

/** Abre uma aba e espera a análise da IA (simulada) aparecer. */
async function abrir(pagina, rota) {
  await pagina.goto(`${SITE}/${rota}`);
  await pagina.locator('.topicos li').first().waitFor({ timeout: 20000 });
  await assentar(pagina);
}

async function salvar(alvo, nome, opcoes = {}) {
  await alvo.screenshot({ path: join(PASTA, nome), animations: 'disabled', ...opcoes });
  console.log('  ✓', nome);
}

const demo = await iniciarDemo();
const navegador = await chromium.launch({ executablePath: CHROMIUM });
try {
  const contexto = await navegador.newContext({ viewport: { width: 1280, height: 900 }, locale: 'pt-BR', timezoneId: 'America/Sao_Paulo' });
  const p = await contexto.newPage();

  // ---------- páginas inteiras ----------
  for (const [rota, nome] of [
    ['relatorio', 'resumo.png'],
    ['receitas', 'receitas.png'],
    ['despesas', 'despesas.png'],
    ['metas', 'metas.png'],
    ['investimentos', 'investimentos.png'],
  ]) {
    await abrir(p, rota);
    await salvar(p, nome, { fullPage: true });
  }

  // ---------- chat: pergunta comum ----------
  await abrir(p, 'despesas');
  const bloco = p.locator('app-bloco-analise').first();
  const campo = bloco.getByPlaceholder('Pergunte sobre isso');
  await campo.fill('Onde dá para cortar gastos?');
  await campo.press('Enter');
  await bloco.locator('.mensagens li').nth(1).waitFor();
  await assentar(p);
  await salvar(bloco, 'chat.png');

  // ---------- chat: lançamento vira cartão para confirmar ----------
  await bloco.getByRole('button', { name: 'Limpar conversa' }).click();
  await campo.fill('Gastei 45 no iFood ontem e paguei 23,40 de Uber');
  await campo.press('Enter');
  await bloco.locator('app-cartao-proposta').nth(1).waitFor();
  await assentar(p);
  await salvar(bloco, 'chat-propostas.png');

  // ---------- adicionar: formulário manual ----------
  await p.getByRole('button', { name: 'Adicionar despesa' }).click();
  const dialogo = p.locator('dialog[open]');
  await dialogo.waitFor();
  await assentar(p, 500);
  await salvar(dialogo, 'nova-despesa.png');

  // ---------- adicionar: extrato OFX → revisão ----------
  await dialogo.getByRole('radio', { name: /Extrato/ }).click();
  await dialogo.locator('input[type=file]').setInputFiles(OFX);
  await dialogo.locator('.linha').first().waitFor({ timeout: 20000 });
  await assentar(p);
  await salvar(dialogo, 'importacao.png');
  await p.keyboard.press('Escape');

  // ---------- celular ----------
  const celular = await navegador.newContext({
    viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true,
    locale: 'pt-BR', timezoneId: 'America/Sao_Paulo',
  });
  const pc = await celular.newPage();
  await abrir(pc, 'relatorio');
  await salvar(pc, 'celular.png');
} finally {
  await navegador.close();
  await demo.encerrar();
}
