// =====================================================================
// Ambiente de demonstração, isolado do seu:
//
//   API de teste   http://127.0.0.1:5137   banco novo numa pasta temporária,
//                                           sem chave do DeepSeek nem da brapi
//   Site de teste  http://127.0.0.1:4310   cópia do frontend com a IA simulada,
//                                           carteira e indicadores de exemplo
//
// O seu myfinance.db, as portas 5036 e 4200 e o seu navegador não são tocados.
// encerrar() para só os processos iniciados aqui e apaga a pasta temporária.
// =====================================================================

import { spawn } from 'node:child_process';
import { cp, mkdtemp, readFile, rm, symlink, writeFile } from 'node:fs/promises';
import { createServer } from 'node:net';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

export const RAIZ = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
export const WEB = join(RAIZ, 'frontend');
export const PORTA_API = 5137;
export const PORTA_SITE = 4310;
export const SITE = `http://127.0.0.1:${PORTA_SITE}`;
export const CHROMIUM = process.env.CHROMIUM ?? '/snap/bin/chromium';

const log = (...a) => console.log('[demo]', ...a);

async function portaLivre(porta) {
  return new Promise((ok) => {
    const s = createServer().once('error', () => ok(false)).once('listening', () => s.close(() => ok(true)));
    s.listen(porta, '127.0.0.1');
  });
}

async function esperar(url, segundos, processo) {
  for (let i = 0; i < segundos; i++) {
    if (processo.exitCode !== null) throw new Error(`O processo para ${url} terminou antes de responder.`);
    try {
      if ((await fetch(url)).ok) return;
    } catch {}
    await new Promise((r) => setTimeout(r, 1000));
  }
  throw new Error(`${url} não respondeu em ${segundos} s.`);
}

/** Inicia em grupo próprio, para encerrar também os filhos (dotnet run, ng serve). */
function iniciar(comando, args, opcoes, arquivoDeLog) {
  const p = spawn(comando, args, { ...opcoes, detached: true, stdio: ['ignore', 'pipe', 'pipe'] });
  const linhas = [];
  for (const fluxo of [p.stdout, p.stderr]) fluxo.on('data', (d) => linhas.push(String(d)));
  p.ultimasLinhas = () => linhas.join('').split('\n').slice(-15).join('\n');
  return p;
}

/** Transações fictícias: os mesmos geradores do modo de exemplo do frontend. */
async function transacoesDeExemplo() {
  const { build } = await import(pathToFileURL(join(WEB, 'node_modules', 'esbuild', 'lib', 'main.js')).href);
  const r = await build({
    entryPoints: [join(WEB, 'src', 'app', 'dados', 'exemplo.ts')],
    bundle: true, format: 'esm', write: false, platform: 'neutral', logLevel: 'silent',
  });
  const modulo = await import(`data:text/javascript;base64,${Buffer.from(r.outputFiles[0].text).toString('base64')}`);
  return modulo.transacoesDeExemplo();
}

/** `publicos`: arquivos extras servidos pelo site (ex.: a moldura do vídeo), { 'nome.html': conteúdo }. */
export async function iniciarDemo({ publicos = {} } = {}) {
  for (const porta of [PORTA_API, PORTA_SITE])
    if (!(await portaLivre(porta))) throw new Error(`A porta ${porta} está ocupada. Feche o que estiver nela e rode de novo.`);

  const pasta = await mkdtemp(join(tmpdir(), 'myfinance-demo-'));
  const processos = [];
  let encerrado = false;
  const encerrar = async () => {
    if (encerrado) return;
    encerrado = true;
    for (const p of processos) {
      try { process.kill(-p.pid, 'SIGTERM'); } catch {}
    }
    await new Promise((r) => setTimeout(r, 1500));
    for (const p of processos) {
      try { process.kill(-p.pid, 'SIGKILL'); } catch {}
    }
    await rm(pasta, { recursive: true, force: true });
    log('ambiente de demonstração encerrado');
  };
  process.once('SIGINT', () => encerrar().then(() => process.exit(130)));

  try {
    // ---------- API com banco novo ----------
    log('subindo a API de demonstração na porta', PORTA_API);
    const api = iniciar('dotnet', ['run', '--project', join(RAIZ, 'backend', 'src', 'MyFinance.Api'), '--no-launch-profile', '--urls', `http://127.0.0.1:${PORTA_API}`], {
      env: {
        ...process.env,
        ASPNETCORE_ENVIRONMENT: 'Development',
        ConnectionStrings__DefaultConnection: `Data Source=${join(pasta, 'demo.db')}`,
        DeepSeek__ApiKey: '', // nada vai para a IA real
        Cotacoes__BrapiToken: '',
      },
    });
    processos.push(api);
    await esperar(`http://127.0.0.1:${PORTA_API}/api/transactions`, 120, api).catch((e) => {
      throw new Error(`${e.message}\n${api.ultimasLinhas()}`);
    });

    const transacoes = await transacoesDeExemplo();
    const propostas = transacoes.map((t) => ({
      acao: 'criar', entidade: 'transacao', origem: 'manual',
      transacao: { descricao: t.description, valor: t.amount, data: t.date, tipo: t.type, categoria: t.category },
    }));
    const semeado = await fetch(`http://127.0.0.1:${PORTA_API}/api/propostas/aplicar`, {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ propostas }),
    });
    if (!semeado.ok) throw new Error(`Não consegui gravar os dados de demonstração: ${semeado.status} ${await semeado.text()}`);
    log(`${propostas.length} lançamentos fictícios gravados`);

    // ---------- cópia do frontend ----------
    log('preparando a cópia do site');
    const web = join(pasta, 'web');
    await cp(WEB, web, { recursive: true, filter: (o) => !/[\\/](node_modules|dist|\.angular)([\\/]|$)/.test(o.slice(WEB.length)) });
    await symlink(join(WEB, 'node_modules'), join(web, 'node_modules'), 'dir');
    const exemplo = join(web, 'src', 'app', 'dados', 'exemplo.ts');
    let s = await readFile(exemplo, 'utf8');
    for (const chave of ['INDICADORES_FIXOS', 'CARTEIRA_DE_EXEMPLO', 'USAR_IA_SIMULADA'])
      s = s.replace(new RegExp(`export const ${chave} = (true|false);`), `export const ${chave} = true;`);
    s = s.replace(/export const TRANSACOES_DE_EXEMPLO = (true|false);/, 'export const TRANSACOES_DE_EXEMPLO = false;');
    await writeFile(exemplo, s);
    // mesmo endereço do site: o ng serve repassa /api para a API de demonstração (sem CORS)
    await writeFile(join(web, 'src', 'app', 'dados', 'api.ts'), "export const API = '/api';\n");
    for (const [nome, conteudo] of Object.entries(publicos)) await writeFile(join(web, 'public', nome), conteudo);
    await writeFile(join(web, 'proxy.conf.json'), JSON.stringify({ '/api': { target: `http://127.0.0.1:${PORTA_API}`, secure: false } }));

    log('subindo o site de demonstração na porta', PORTA_SITE);
    const site = iniciar(process.execPath, [join(web, 'node_modules', '@angular', 'cli', 'bin', 'ng.js'), 'serve',
      '--port', String(PORTA_SITE), '--host', '127.0.0.1', '--proxy-config', 'proxy.conf.json', '--no-hmr', '--no-open'], { cwd: web, env: { ...process.env, NG_CLI_ANALYTICS: 'false' } });
    processos.push(site);
    await esperar(SITE, 180, site).catch((e) => {
      throw new Error(`${e.message}\n${site.ultimasLinhas()}`);
    });
    log('pronto:', SITE);
    return { encerrar, pasta };
  } catch (e) {
    await encerrar();
    throw e;
  }
}

/** Espera o Angular terminar de desenhar e as animações de entrada pararem. */
export async function assentar(pagina, ms = 700) {
  await pagina.waitForLoadState('networkidle').catch(() => {});
  await pagina.waitForTimeout(ms);
}
