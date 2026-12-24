// Abre as telas num Chrome sem janela, com o processador e a internet de um celular, e mede o que a pessoa sente: quando
// a tela aparece, quanto tempo ela fica travada e quanto se baixa. Sem dependências: node telas.mjs <arquivo.json>, que já
// existe (o de medir.mjs) e ganha as telas.
import { spawn } from 'node:child_process';
import { mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { arredondar, EMPRESA, OPERACAO, Pessoa, quantil } from './pessoa.mjs';

const [arquivo] = process.argv.slice(2);
const SENHA = process.env.SENHA, VEZES = Number(process.env.VEZES ?? 5);
const CELULAR = { largura: 390, altura: 844, escala: 2.6, movel: true, freio: 4, rede: { latency: 150, downloadThroughput: 1.6e6 / 8, uploadThroughput: 750e3 / 8 } };
const ESCRITORIO = { largura: 1366, altura: 768, escala: 1, movel: false, freio: 2, rede: { latency: 40, downloadThroughput: 10e6 / 8, uploadThroughput: 5e6 / 8 } };

const chrome = spawn('google-chrome', ['--headless=new', '--remote-debugging-port=9333', '--ignore-certificate-errors', '--no-first-run', '--disable-extensions',
  '--disable-background-networking', '--disable-component-update', '--host-resolver-rules=MAP *.bancada.test 127.0.0.1', `--user-data-dir=${mkdtempSync(join(tmpdir(), 'chrome-'))}`, 'about:blank'],
{ stdio: 'ignore' });
const esperar = ms => new Promise(seguir => setTimeout(seguir, ms));
let endereco;
for (let i = 0; i < 50 && !endereco; i++) {
  await esperar(200);
  endereco = await fetch('http://127.0.0.1:9333/json/version').then(r => r.json()).then(r => r.webSocketDebuggerUrl, () => undefined);
}
const fio = new WebSocket(endereco);
await new Promise(seguir => { fio.onopen = seguir; });
let numero = 0;
const pendentes = new Map(), ouvintes = new Map();
fio.onmessage = ({ data }) => {
  const recado = JSON.parse(data);
  if (recado.id) {
    const { seguir, falhar } = pendentes.get(recado.id);
    pendentes.delete(recado.id);
    if (recado.error) falhar(new Error(recado.error.message)); else seguir(recado.result);
  } else ouvintes.get(recado.sessionId)?.(recado.method, recado.params);
};
const pedir = (method, params = {}, sessionId) => new Promise((seguir, falhar) => {
  pendentes.set(++numero, { seguir, falhar });
  fio.send(JSON.stringify({ id: numero, method, params, sessionId }));
});

const OLHO = `(() => {
  const m = window.__medidas = { fcp: 0, lcp: 0, travado: 0, maior: 0, pulo: 0 };
  new PerformanceObserver(l => { for (const e of l.getEntries()) if (e.name === 'first-contentful-paint') m.fcp = e.startTime; }).observe({ type: 'paint', buffered: true });
  new PerformanceObserver(l => { for (const e of l.getEntries()) { m.lcp = e.startTime; m.oque = (e.element?.tagName ?? '') + ' ' + (e.element?.className ?? '').toString().slice(0, 60) + ' ' + (e.url ?? '').slice(-60); } }).observe({ type: 'largest-contentful-paint', buffered: true });
  new PerformanceObserver(l => { for (const e of l.getEntries()) { m.travado += Math.max(0, e.duration - 50); m.maior = Math.max(m.maior, e.duration); m.fim = e.startTime + e.duration; } }).observe({ type: 'longtask', buffered: true });
  new PerformanceObserver(l => { for (const e of l.getEntries()) if (!e.hadRecentInput) m.pulo += e.value; }).observe({ type: 'layout-shift', buffered: true });
})()`;

/** Abre a tela numa aba nova da mesma pessoa e espera ela sossegar. */
async function abrir(contexto, aparelho, url, pronto) {
  const { targetId } = await pedir('Target.createTarget', { url: 'about:blank', browserContextId: contexto });
  const { sessionId } = await pedir('Target.attachToTarget', { targetId, flatten: true });
  const na = (metodo, params) => pedir(metodo, params, sessionId);
  let bytes = 0, js = 0, pedidos = 0, abertos = 0, ultimo = Date.now();
  const tipos = new Map(), lista = [];
  ouvintes.set(sessionId, (metodo, p) => {
    if (!metodo.startsWith('Network.')) return;
    ultimo = Date.now();
    if (metodo === 'Network.requestWillBeSent') { pedidos++; abertos++; tipos.set(p.requestId, { tipo: p.type, url: p.request.url, inicio: p.timestamp }); }
    if (metodo === 'Network.loadingFinished' || metodo === 'Network.loadingFailed') {
      abertos--;
      const pedido = tipos.get(p.requestId);
      if (!p.encodedDataLength || !pedido) return;
      bytes += p.encodedDataLength;
      if (pedido.tipo === 'Script') js += p.encodedDataLength;
      lista.push(`${Math.round(p.encodedDataLength / 1024)} KB ${pedido.url.replace(/^https:\/\/[^/]+/, '').slice(0, 90)}`);
    }
  });
  await Promise.all([na('Page.enable'), na('Network.enable'), na('Runtime.enable'),
    na('Emulation.setDeviceMetricsOverride', { width: aparelho.largura, height: aparelho.altura, deviceScaleFactor: aparelho.escala, mobile: aparelho.movel }),
    na('Emulation.setCPUThrottlingRate', { rate: aparelho.freio }), na('Network.emulateNetworkConditions', { offline: false, ...aparelho.rede }),
    na('Page.addScriptToEvaluateOnNewDocument', { source: OLHO })]);
  const inicio = Date.now();
  await na('Page.navigate', { url });
  let visto = 0;
  while (Date.now() - inicio < 25_000) {
    await esperar(100);
    if (!visto) {
      const { result } = await na('Runtime.evaluate', { expression: `!!document.querySelector(${JSON.stringify(pronto)})` });
      if (result.value) visto = Date.now() - inicio;
    }
    if (visto && abertos <= 0 && Date.now() - ultimo > 1200) break;
  }
  const { result } = await na('Runtime.evaluate', { expression: 'JSON.stringify(window.__medidas)' });
  const { metrics } = await na('Performance.enable').then(() => na('Performance.getMetrics'));
  const medidas = JSON.parse(result.value);
  const metrica = nome => metrics.find(item => item.name === nome)?.value ?? 0;
  ouvintes.delete(sessionId);
  await pedir('Target.closeTarget', { targetId });
  return { 'aparece (FCP) ms': medidas.fcp, 'conteúdo (LCP) ms': medidas.lcp, 'pronta ms': visto || 25_000, 'travada ms': medidas.travado, 'maior trava ms': medidas.maior,
    'pulo ×1000': medidas.pulo * 1000, 'nós na página': metrica('Nodes'), pedidos, 'KB na rede': bytes / 1024, 'KB de JavaScript': js / 1024, lista, oque: medidas.oque };
}

const participante = new Pessoa(EMPRESA), admin = new Pessoa(EMPRESA), operador = new Pessoa(OPERACAO);
await participante.entrar('pessoa42', SENHA);
await admin.entrar('admin', SENHA);
await operador.entrar('operador', SENHA);
const casa = await participante.json('GET', '/api/learning/home');
const dia = casa.experiences.find(item => item.lessons.some(aula => !aula.isBonus && !aula.isCompleted)) ?? casa.experiences[0];

const telas = [
  ['login, primeira visita', null, CELULAR, '/login', 'input[type=password]', false],
  ['início do participante, primeira visita', participante, CELULAR, '/learning', 'main a[href*="/learning/"], main button', false],
  ['início do participante, de volta', participante, CELULAR, '/learning', 'main a[href*="/learning/"], main button', true],
  ['dia com vídeo, de volta', participante, CELULAR, `/learning/tracks/${dia.track.id}`, 'video', true],
  ['adm: visão geral, de volta', admin, ESCRITORIO, '/admin/dashboard', 'main table, main svg, main h2', true],
  ['adm: colaboradores, de volta', admin, ESCRITORIO, '/admin/cadastro', 'main table tbody tr, main li', true],
  ['adm: participação, de volta', admin, ESCRITORIO, '/admin/learning', 'main table tbody tr', true],
  ['ops: painel, de volta', operador, ESCRITORIO, '/platform', 'main h1, main h2', true],
  ['ops: biblioteca de vídeos, de volta', operador, ESCRITORIO, '/platform/videos', 'main img, main article, main li', true],
];
const medidas = [];
for (const [nome, pessoa, aparelho, caminho, pronto, volta] of telas) {
  const host = pessoa?.host ?? EMPRESA, vezes = [];
  for (let i = 0; i < VEZES; i++) {
    const { browserContextId } = await pedir('Target.createBrowserContext');
    try {
      if (pessoa) {
        await pedir('Storage.setCookies', { browserContextId, cookies: [...pessoa.cookies].map(([name, value]) => ({ name, value, url: `https://${host}/`, path: '/', secure: true, httpOnly: true })) });
      }
      if (volta) await abrir(browserContextId, { ...aparelho, freio: 1, rede: { latency: 0, downloadThroughput: -1, uploadThroughput: -1 } }, `https://${host}${caminho}`, pronto);
      vezes.push(await abrir(browserContextId, aparelho, `https://${host}${caminho}`, pronto));
    } catch (erro) { console.log(`!! ${nome}: ${erro.message}`); }
    await pedir('Target.disposeBrowserContext', { browserContextId });
  }
  if (!vezes.length) continue;
  const nomes = Object.keys(vezes[0]).filter(chave => typeof vezes[0][chave] === 'number');
  medidas.push({ nome, medidas: Object.fromEntries(nomes.map(chave => [chave, arredondar(quantil(vezes.map(vez => vez[chave]), 0.5), 0)])), lista: vezes[0].lista, oque: vezes[0].oque });
  console.log(nome, JSON.stringify(medidas.at(-1).medidas), vezes[0].oque);
  console.log('   ' + vezes[0].lista.slice(0, 40).join(' · '));
}
writeFileSync(arquivo, JSON.stringify({ ...JSON.parse(readFileSync(arquivo, 'utf8')), telas: medidas }, null, 1));
chrome.kill();
process.exit(0);
