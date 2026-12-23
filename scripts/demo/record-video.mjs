// =====================================================================
// RECORD VIDEO (vídeo de demonstração)
//
// O QUE FAZ: percorre o MyFinance com dados fictícios e grava o resultado
//            em docs/video/: demo.mp4 (completo) e demo.gif (só trechos).
//
//   cd scripts/demo && npm install && npm run video
//
// FLUXO:
//   startDemo ─► abre a moldura ─► roda as cenas ─► quadros JPEG ─► ffmpeg
//
// LEGENDA:
//   moldura = página que mostra o app num iframe, com a legenda e o cursor
//             por fora. Assim nada disso precisa existir dentro do app, e as
//             janelas (<dialog>) não cobrem a legenda.
//   quadro  = imagem que o navegador envia quando algo muda na tela
// =====================================================================

import { execFile } from 'node:child_process';
import { mkdir, stat, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { promisify } from 'node:util';
import ffmpegPath from 'ffmpeg-static';
import { chromium } from 'playwright-core';
import { CHROMIUM, ROOT, SITE_URL, startDemo } from './environment.mjs';

const run = promisify(execFile);
const VIDEO_FOLDER = join(ROOT, 'docs', 'video');
const SAMPLE_OFX = join(ROOT, 'docs', 'demo', 'extrato-demo.ofx');
const SIZE = { width: 1280, height: 720 };
/** Altura do app na moldura; o resto é a faixa da legenda. */
const APP_HEIGHT = 656;
/** Cenas que entram no GIF: ele precisa ser leve para abrir junto com o README. */
const GIF_SCENES = ['chat', 'import'];

const FRAME_HTML = `<!DOCTYPE html>
<html lang="pt-BR"><head><meta charset="utf-8"><title>MyFinance</title>
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Instrument+Sans:wght@400;500;600;700&display=swap">
<style>
  * { box-sizing: border-box; margin: 0; }
  body { width: 1280px; height: 720px; overflow: hidden; background: #ddf0e4; font-family: 'Instrument Sans', sans-serif; }
  #app { display: block; margin: 0 auto; width: 1280px; height: ${APP_HEIGHT}px; border: 0; background: #f6f8f6; }
  body.phone #app { width: 390px; }
  footer { position: absolute; inset: auto 0 0; height: 64px; padding: 0 28px; background: #14532d; color: #fff;
           display: flex; align-items: center; justify-content: space-between; }
  #caption { font-size: 23px; font-weight: 600; transition: opacity .2s; }
  .note { font-size: 15px; opacity: .8; }
  #cursor, #click, #intro { pointer-events: none; } /* ficam por cima, mas o clique vai para o app */
  #cursor { position: absolute; left: 0; top: 0; width: 26px; transform: translate(640px, 420px);
            transition: transform .6s cubic-bezier(.3,.7,.2,1); filter: drop-shadow(0 1px 2px #0006); }
  #click { position: absolute; width: 44px; height: 44px; margin: -22px; border-radius: 50%; background: #1f7a4c66; opacity: 0; }
  #click.on { animation: click .45s ease-out; }
  @keyframes click { from { opacity: 1; transform: scale(.2); } to { opacity: 0; transform: scale(1.2); } }
  #intro { position: absolute; inset: 0; background: #14532d; color: #fff; display: grid; place-content: center; gap: 14px;
           text-align: center; transition: opacity .5s; }
  #intro h1 { font-size: 68px; } #intro p { font-size: 26px; opacity: .9; }
</style></head><body>
<iframe id="app" src="/relatorio"></iframe>
<footer><span id="caption"></span><span class="note">Dados fictícios · IA simulada</span></footer>
<svg id="cursor" viewBox="0 0 24 24"><path d="M4 2l15 12-7 .8L8.5 21z" fill="#111" stroke="#fff" stroke-width="1.5"/></svg>
<div id="click"></div>
<div id="intro"><h1>MyFinance</h1><p>Agentes de IA que analisam suas finanças</p></div>
</body></html>`;

const pause = (ms) => new Promise((r) => setTimeout(r, ms));

/** Guarda os quadros da tela com o instante de cada um. O navegador só envia quadro quando algo muda. */
async function startRecording(page, folder) {
  await mkdir(folder);
  const session = await page.context().newCDPSession(page);
  const frames = [];
  const writes = [];
  session.on('Page.screencastFrame', ({ data, metadata, sessionId }) => {
    session.send('Page.screencastFrameAck', { sessionId }).catch(() => {});
    const file = `${String(frames.length).padStart(5, '0')}.jpg`;
    frames.push({ file, time: metadata.timestamp });
    writes.push(writeFile(join(folder, file), data, 'base64'));
  });
  await session.send('Page.startScreencast', { format: 'jpeg', quality: 95, maxWidth: SIZE.width, maxHeight: SIZE.height });
  return async () => {
    const end = Date.now() / 1000;
    await session.send('Page.stopScreencast');
    await Promise.all(writes);
    // cada quadro dura até o próximo; o último entra duas vezes por exigência do concat do ffmpeg
    const lines = frames.map((f, i) => `file '${f.file}'\nduration ${Math.max((frames[i + 1]?.time ?? end) - f.time, 0.001).toFixed(4)}`);
    const list = join(folder, 'frames.txt');
    await writeFile(list, `${lines.join('\n')}\nfile '${frames.at(-1).file}'\n`);
    return { list, start: frames[0].time };
  };
}

/** Ações que uma pessoa faria, no ritmo de quem assiste. */
function createActor(page, app) {
  async function pointAt(target) {
    const isVisible = (b) => b && b.y >= 0 && b.y + b.height <= APP_HEIGHT;
    let box = await target.boundingBox();
    if (!isVisible(box)) {
      await target.evaluate((el) => el.scrollIntoView({ block: 'center', behavior: 'smooth' }));
      await pause(800);
      box = await target.boundingBox();
    }
    if (!isVisible(box)) throw new Error(`O cursor não alcança o alvo: ${target}`);
    const x = box.x + box.width / 2;
    const y = box.y + box.height / 2;
    await page.evaluate(([x, y]) => (document.getElementById('cursor').style.transform = `translate(${x}px, ${y}px)`), [x, y]);
    await pause(650);
    return { x, y };
  }
  return {
    async caption(text) {
      await page.evaluate(async (text) => {
        const el = document.getElementById('caption');
        el.style.opacity = 0;
        await new Promise((r) => setTimeout(r, 200));
        el.textContent = text;
        el.style.opacity = 1;
      }, text);
    },
    async click(target) {
      const { x, y } = await pointAt(target);
      await page.evaluate(([x, y]) => {
        const el = document.getElementById('click');
        Object.assign(el.style, { left: `${x}px`, top: `${y}px` });
        el.classList.remove('on');
        void el.offsetWidth; // reinicia a animação
        el.classList.add('on');
      }, [x, y]);
      await page.mouse.click(x, y);
    },
    /** Rola até o alvo ficar a `top` pixels do topo do app. */
    async scrollTo(target, top = 90) {
      await target.evaluate((el, top) => window.scrollTo({ top: el.getBoundingClientRect().top + scrollY - top, behavior: 'smooth' }), top);
      await pause(800);
    },
    async type(target, text) {
      await this.click(target);
      await target.pressSequentially(text, { delay: 35 });
    },
    openTab(name) {
      return this.click(app.locator('app-top-bar').getByRole('link', { name, exact: true }));
    },
  };
}

/** Roteiro. Cada cena tem um nome para o GIF poder escolher só algumas. */
function createScenes(page, app, actor) {
  const block = app.locator('app-analysis-block').first();
  const analysisReady = () => app.locator('.topics li').first().waitFor({ timeout: 20000 });
  return {
    async overview() {
      await actor.caption('Resumo: a IA lê o mês e diz o que importa');
      await pause(2500);
      await actor.scrollTo(app.locator('.insights'), 180);
      await pause(1600);
    },
    async expenses() {
      await actor.openTab('Despesas');
      await analysisReady();
      await actor.caption('Despesas: análise, gráfico e lista do período');
      await pause(1500);
      const chart = app.locator('app-category-chart');
      await actor.scrollTo(chart);
      await actor.click(chart.getByRole('button', { name: 'Pizza' }));
      await pause(1000);
      await actor.click(chart.getByRole('button', { name: 'Barras' }));
      await pause(700);
      await actor.click(chart.locator('.bars button').nth(1));
      await actor.caption('Clicar numa categoria filtra a lista');
      await pause(1400);
      await actor.click(chart.locator('.bars button').nth(1));
    },
    async chat() {
      await actor.caption('Chat: conte o gasto e a IA prepara o lançamento');
      await actor.scrollTo(block, 90);
      const question = block.getByPlaceholder('Pergunte sobre isso');
      await actor.type(question, 'Gastei 45 no iFood ontem');
      await question.press('Enter');
      const card = block.locator('app-proposal-card').first();
      await card.waitFor();
      await actor.caption('Nada é gravado sem a sua confirmação');
      await pause(1400);
      await actor.click(card.getByRole('button', { name: 'Confirmar' }));
      await card.getByRole('button', { name: 'Confirmar' }).waitFor({ state: 'detached' });
      await pause(1100);
      await actor.scrollTo(app.locator('app-transaction-table'));
      await actor.caption('Confirmado: o lançamento já está na lista');
      await pause(1500);
    },
    async import() {
      await actor.scrollTo(app.locator('.page-header'), 90);
      await actor.click(app.getByRole('button', { name: 'Adicionar despesa' }));
      const dialog = app.locator('dialog[open]');
      await dialog.waitFor();
      await actor.caption('Importar extrato: OFX, CSV, Excel, PDF ou imagem');
      await pause(500);
      await actor.click(dialog.getByRole('radio', { name: /Extrato/ }));
      await pause(900);
      await dialog.locator('input[type=file]').setInputFiles(SAMPLE_OFX);
      await dialog.locator('.row').first().waitFor({ timeout: 20000 });
      await actor.caption('Categorias sugeridas e repetidos desmarcados');
      await pause(2300);
      await actor.click(dialog.getByRole('button', { name: /Adicionar 3/ }));
      await dialog.waitFor({ state: 'hidden' });
      await pause(1400);
    },
    async goals() {
      await actor.openTab('Metas');
      await analysisReady();
      await actor.caption('Metas: sugestões que levam em conta seu momento');
      await pause(1100);
      await actor.scrollTo(block, 90);
      await pause(1500);
      await actor.scrollTo(app.locator('.goals'), 130);
      await pause(1300);
    },
    async investments() {
      await actor.openTab('Investimentos');
      await analysisReady();
      await actor.caption('Investimentos: carteira, alocação e rendimento');
      await pause(1700);
      await actor.scrollTo(block, 90);
      await pause(1600);
    },
    async phone() {
      await page.evaluate(() => {
        document.getElementById('cursor').style.opacity = 0;
        document.body.classList.add('phone');
      });
      await app.locator('body').evaluate(() => window.scrollTo(0, 0));
      await app.locator('app-top-bar').getByRole('link', { name: 'Resumo', exact: true }).click();
      await analysisReady();
      await actor.caption('No celular, as abas viram uma barra embaixo');
      await pause(1600);
      await actor.scrollTo(app.locator('.insights'), 300);
      await pause(1500);
    },
  };
}

const demo = await startDemo({ publicFiles: { 'video-frame.html': FRAME_HTML } });
let browser;
try {
  browser = await chromium.launch({ executablePath: CHROMIUM });
  const context = await browser.newContext({ viewport: SIZE, locale: 'pt-BR', timezoneId: 'America/Sao_Paulo' });
  const page = await context.newPage();
  page.setDefaultTimeout(10000);
  const problems = [];
  page.on('pageerror', (e) => problems.push(String(e)));
  page.on('console', (m) => m.type() === 'error' && problems.push(m.text()));

  await page.goto(`${SITE_URL}/video-frame.html`);
  const app = page.frameLocator('#app');
  await app.locator('.insights li').first().waitFor({ timeout: 20000 });
  await page.evaluate(() => document.fonts.ready);

  const framesFolder = join(demo.folder, 'frames');
  const stopRecording = await startRecording(page, framesFolder);
  const actor = createActor(page, app);
  const marks = {};
  await pause(1400);
  await page.evaluate(() => (document.getElementById('intro').style.opacity = 0));
  await pause(500);
  for (const [name, scene] of Object.entries(createScenes(page, app, actor))) {
    const start = Date.now() / 1000;
    await scene();
    marks[name] = { start, end: Date.now() / 1000 };
    console.log(`  ✓ cena ${name}: ${(marks[name].end - start).toFixed(1)} s`);
  }
  const { list, start } = await stopRecording();
  if (problems.length) throw new Error(`O site mostrou erros durante a gravação:\n${problems.join('\n')}`);

  // ---------- quadros → mp4 → gif ----------
  await mkdir(VIDEO_FOLDER, { recursive: true });
  const mp4 = join(VIDEO_FOLDER, 'demo.mp4');
  const gif = join(VIDEO_FOLDER, 'demo.gif');
  await run(ffmpegPath, ['-y', '-loglevel', 'error', '-f', 'concat', '-i', list,
    '-vf', 'fps=30,scale=in_range=full:out_range=tv,format=yuv420p', '-c:v', 'libx264', '-crf', '20', '-preset', 'slow', '-movflags', '+faststart', mp4]);
  const inGif = GIF_SCENES.map((n) => `between(t,${(marks[n].start - start).toFixed(2)},${(marks[n].end - start).toFixed(2)})`).join('+');
  await run(ffmpegPath, ['-y', '-loglevel', 'error', '-i', mp4,
    '-vf', `select='${inGif}',setpts=N/30/TB,fps=10,scale=960:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=128[p];[b][p]paletteuse=dither=none:diff_mode=rectangle`, gif]);
  for (const file of [mp4, gif]) console.log('  ✓', file, `${((await stat(file)).size / 1e6).toFixed(1)} MB`);
} finally {
  await browser?.close();
  await demo.stop();
}
