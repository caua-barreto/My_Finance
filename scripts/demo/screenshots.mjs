// =====================================================================
// SCREENSHOTS (prints do README)
//
// O QUE FAZ: refaz os prints de docs/img/ com dados fictícios.
//
//   cd scripts/demo && npm install && npm run screenshots
//
// Sobe o ambiente de demonstração (environment.mjs), tira os prints no Chromium
// do sistema (variável CHROMIUM para usar outro) e encerra tudo no fim.
// =====================================================================

import { join } from 'node:path';
import { chromium } from 'playwright-core';
import { CHROMIUM, ROOT, SITE_URL, settle, startDemo } from './environment.mjs';

const IMAGES_FOLDER = join(ROOT, 'docs', 'img');
const SAMPLE_OFX = join(ROOT, 'docs', 'demo', 'extrato-demo.ofx');

/** Abre uma aba e espera a análise da IA (simulada) aparecer. */
async function openTab(page, route) {
  await page.goto(`${SITE_URL}/${route}`);
  await page.locator('.topics li').first().waitFor({ timeout: 20000 });
  await settle(page);
}

async function saveScreenshot(target, name, options = {}) {
  await target.screenshot({ path: join(IMAGES_FOLDER, name), animations: 'disabled', ...options });
  console.log('  ✓', name);
}

const demo = await startDemo();
const browser = await chromium.launch({ executablePath: CHROMIUM });
try {
  const context = await browser.newContext({ viewport: { width: 1280, height: 900 }, locale: 'pt-BR', timezoneId: 'America/Sao_Paulo' });
  const page = await context.newPage();

  // ---------- páginas inteiras ----------
  for (const [route, name] of [
    ['relatorio', 'resumo.png'],
    ['receitas', 'receitas.png'],
    ['despesas', 'despesas.png'],
    ['metas', 'metas.png'],
    ['investimentos', 'investimentos.png'],
  ]) {
    await openTab(page, route);
    await saveScreenshot(page, name, { fullPage: true });
  }

  // ---------- chat: pergunta comum ----------
  await openTab(page, 'despesas');
  const block = page.locator('app-analysis-block').first();
  const question = block.getByPlaceholder('Pergunte sobre isso');
  await question.fill('Onde dá para cortar gastos?');
  await question.press('Enter');
  await block.locator('.messages .from-ai:not(.typing)').waitFor(); // a resposta, não os três pontinhos
  await settle(page);
  await saveScreenshot(block, 'chat.png');

  // ---------- chat: lançamento vira cartão para confirmar ----------
  await block.getByRole('button', { name: 'Limpar conversa' }).click();
  await question.fill('Gastei 45 no iFood ontem e paguei 23,40 de Uber');
  await question.press('Enter');
  await block.locator('app-proposal-card').nth(1).waitFor();
  await settle(page);
  await saveScreenshot(block, 'chat-propostas.png');

  // ---------- adicionar: formulário manual ----------
  await page.getByRole('button', { name: 'Adicionar despesa' }).click();
  const dialog = page.locator('dialog[open]');
  await dialog.waitFor();
  await settle(page, 500);
  await saveScreenshot(dialog, 'nova-despesa.png');

  // ---------- adicionar: extrato OFX → revisão ----------
  await dialog.getByRole('radio', { name: /Extrato/ }).click();
  await dialog.locator('input[type=file]').setInputFiles(SAMPLE_OFX);
  await dialog.locator('.row').first().waitFor({ timeout: 20000 });
  await settle(page);
  await saveScreenshot(dialog, 'importacao.png');
  await page.keyboard.press('Escape');

  // ---------- celular ----------
  const phone = await browser.newContext({
    viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true,
    locale: 'pt-BR', timezoneId: 'America/Sao_Paulo',
  });
  const phonePage = await phone.newPage();
  await openTab(phonePage, 'relatorio');
  await saveScreenshot(phonePage, 'celular.png');
} finally {
  await browser.close();
  await demo.stop();
}
