// =====================================================================
// DEMO ENVIRONMENT (ambiente de demonstração)
//
// O QUE FAZ: sobe uma API e um site só para demonstração, isolados do seu.
// USADO POR: screenshots.mjs
//
// FLUXO:
//   API com banco novo ─► grava as transações de exemplo ─► copia o
//   frontend ─► liga os dados de exemplo na cópia ─► sobe o site
//
// LEGENDA:
//   API de teste   http://127.0.0.1:5137   banco novo numa pasta temporária,
//                                           sem chave do DeepSeek nem da brapi
//   Site de teste  http://127.0.0.1:4310   cópia do frontend com a IA simulada,
//                                           carteira e indicadores de exemplo
//
// O seu myfinance.db, as portas 5036 e 4200 e o seu navegador não são tocados.
// stop() para só os processos iniciados aqui e apaga a pasta temporária.
// =====================================================================

import { spawn } from 'node:child_process';
import { cp, mkdtemp, readFile, rm, symlink, writeFile } from 'node:fs/promises';
import { createServer } from 'node:net';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

export const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
export const FRONTEND = join(ROOT, 'frontend');
export const API_PORT = 5137;
export const SITE_PORT = 4310;
export const SITE_URL = `http://127.0.0.1:${SITE_PORT}`;
export const CHROMIUM = process.env.CHROMIUM ?? '/snap/bin/chromium';

/** Como a cópia do site roda: transações vêm da API de teste; o resto é de exemplo. */
const SAMPLE_MODE = {
  USE_SAMPLE_TRANSACTIONS: false,
  USE_SAMPLE_INDICATORS: true,
  USE_SAMPLE_PORTFOLIO: true,
  USE_SIMULATED_AI: true,
};

const log = (...a) => console.log('[demo]', ...a);

async function isPortFree(port) {
  return new Promise((ok) => {
    const s = createServer().once('error', () => ok(false)).once('listening', () => s.close(() => ok(true)));
    s.listen(port, '127.0.0.1');
  });
}

async function waitForUrl(url, seconds, child) {
  for (let i = 0; i < seconds; i++) {
    if (child.exitCode !== null) throw new Error(`O processo para ${url} terminou antes de responder.`);
    try {
      if ((await fetch(url)).ok) return;
    } catch {}
    await new Promise((r) => setTimeout(r, 1000));
  }
  throw new Error(`${url} não respondeu em ${seconds} s.`);
}

/** Inicia em grupo próprio, para encerrar também os filhos (dotnet run, ng serve). */
function start(command, args, options) {
  const p = spawn(command, args, { ...options, detached: true, stdio: ['ignore', 'pipe', 'pipe'] });
  const lines = [];
  for (const stream of [p.stdout, p.stderr]) stream.on('data', (d) => lines.push(String(d)));
  p.lastLines = () => lines.join('').split('\n').slice(-15).join('\n');
  return p;
}

/** Transações fictícias: os mesmos geradores do modo de exemplo do frontend. */
async function loadSampleTransactions() {
  const { build } = await import(pathToFileURL(join(FRONTEND, 'node_modules', 'esbuild', 'lib', 'main.js')).href);
  const r = await build({
    entryPoints: [join(FRONTEND, 'src', 'app', 'features', 'transactions', 'data', 'transactions.sample.ts')],
    bundle: true, format: 'esm', write: false, platform: 'neutral', logLevel: 'silent',
  });
  const module = await import(`data:text/javascript;base64,${Buffer.from(r.outputFiles[0].text).toString('base64')}`);
  return module.sampleTransactions();
}

/** `publicFiles`: arquivos extras servidos pelo site (ex.: a moldura do vídeo), { 'nome.html': conteúdo }. */
export async function startDemo({ publicFiles = {} } = {}) {
  for (const port of [API_PORT, SITE_PORT])
    if (!(await isPortFree(port))) throw new Error(`A porta ${port} está ocupada. Feche o que estiver nela e rode de novo.`);

  const folder = await mkdtemp(join(tmpdir(), 'myfinance-demo-'));
  const processes = [];
  let stopped = false;
  const stop = async () => {
    if (stopped) return;
    stopped = true;
    for (const p of processes) {
      try { process.kill(-p.pid, 'SIGTERM'); } catch {}
    }
    await new Promise((r) => setTimeout(r, 1500));
    for (const p of processes) {
      try { process.kill(-p.pid, 'SIGKILL'); } catch {}
    }
    await rm(folder, { recursive: true, force: true });
    log('ambiente de demonstração encerrado');
  };
  process.once('SIGINT', () => stop().then(() => process.exit(130)));

  try {
    // ---------- API com banco novo ----------
    log('subindo a API de demonstração na porta', API_PORT);
    const api = start('dotnet', ['run', '--project', join(ROOT, 'backend', 'src', 'MyFinance.Api'), '--no-launch-profile', '--urls', `http://127.0.0.1:${API_PORT}`], {
      env: {
        ...process.env,
        ASPNETCORE_ENVIRONMENT: 'Development',
        ConnectionStrings__DefaultConnection: `Data Source=${join(folder, 'demo.db')}`,
        DeepSeek__ApiKey: '', // nada vai para a IA real
        Cotacoes__BrapiToken: '',
      },
    });
    processes.push(api);
    await waitForUrl(`http://127.0.0.1:${API_PORT}/api/transactions`, 120, api).catch((e) => {
      throw new Error(`${e.message}\n${api.lastLines()}`);
    });

    const transactions = await loadSampleTransactions();
    const proposals = transactions.map((t) => ({
      acao: 'criar', entidade: 'transacao', origem: 'manual',
      transacao: { descricao: t.description, valor: t.amount, data: t.date, tipo: t.type, categoria: t.category },
    }));
    const seeded = await fetch(`http://127.0.0.1:${API_PORT}/api/propostas/aplicar`, {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ propostas: proposals }),
    });
    if (!seeded.ok) throw new Error(`Não consegui gravar os dados de demonstração: ${seeded.status} ${await seeded.text()}`);
    log(`${proposals.length} lançamentos fictícios gravados`);

    // ---------- cópia do frontend ----------
    log('preparando a cópia do site');
    const web = join(folder, 'web');
    await cp(FRONTEND, web, { recursive: true, filter: (o) => !/[\\/](node_modules|dist|\.angular)([\\/]|$)/.test(o.slice(FRONTEND.length)) });
    await symlink(join(FRONTEND, 'node_modules'), join(web, 'node_modules'), 'dir');
    const sampleModeFile = join(web, 'src', 'app', 'core', 'sample-mode.ts');
    let sampleMode = await readFile(sampleModeFile, 'utf8');
    for (const [key, value] of Object.entries(SAMPLE_MODE)) {
      const line = new RegExp(`export const ${key} = (true|false);`);
      // sem este aviso, renomear uma chave faria a demonstração usar dados de verdade em silêncio
      if (!line.test(sampleMode)) throw new Error(`Não achei a chave ${key} em core/sample-mode.ts.`);
      sampleMode = sampleMode.replace(line, `export const ${key} = ${value};`);
    }
    await writeFile(sampleModeFile, sampleMode);
    // mesmo endereço do site: o ng serve repassa /api para a API de demonstração (sem CORS)
    await writeFile(join(web, 'src', 'app', 'core', 'api.config.ts'), "export const API_URL = '/api';\n");
    for (const [name, content] of Object.entries(publicFiles)) await writeFile(join(web, 'public', name), content);
    await writeFile(join(web, 'proxy.conf.json'), JSON.stringify({ '/api': { target: `http://127.0.0.1:${API_PORT}`, secure: false } }));

    log('subindo o site de demonstração na porta', SITE_PORT);
    const site = start(process.execPath, [join(web, 'node_modules', '@angular', 'cli', 'bin', 'ng.js'), 'serve',
      '--port', String(SITE_PORT), '--host', '127.0.0.1', '--proxy-config', 'proxy.conf.json', '--no-hmr', '--no-open'], { cwd: web, env: { ...process.env, NG_CLI_ANALYTICS: 'false' } });
    processes.push(site);
    await waitForUrl(SITE_URL, 180, site).catch((e) => {
      throw new Error(`${e.message}\n${site.lastLines()}`);
    });
    log('pronto:', SITE_URL);
    return { stop, folder };
  } catch (e) {
    await stop();
    throw e;
  }
}

/** Espera o Angular terminar de desenhar e as animações de entrada pararem. */
export async function settle(page, ms = 700) {
  await page.waitForLoadState('networkidle').catch(() => {});
  await page.waitForTimeout(ms);
}
