// Um Chrome sem janela com o processador e a internet de um celular ou de um escritório, por CDP puro: sem dependências.
import { spawn } from 'node:child_process';
import { createHash } from 'node:crypto';
import { mkdtempSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import tls from 'node:tls';

export const CELULAR = { largura: 390, altura: 844, escala: 2.6, movel: true, freio: 4, rede: { latency: 150, downloadThroughput: 1.6e6 / 8, uploadThroughput: 750e3 / 8 } };
export const ESCRITORIO = { largura: 1366, altura: 768, escala: 1, movel: false, freio: 2, rede: { latency: 40, downloadThroughput: 10e6 / 8, uploadThroughput: 5e6 / 8 } };
/** O mesmo aparelho sem freio nenhum: para o que não está sendo medido. */
export const solto = aparelho => ({ ...aparelho, freio: 1, rede: { latency: 0, downloadThroughput: -1, uploadThroughput: -1 } });
export const esperar = ms => new Promise(seguir => setTimeout(seguir, ms));

// o certificado da bancada é aceito pela chave: com a permissão para qualquer um, o Chrome não guarda nada do que baixa
const chave = await new Promise((seguir, falhar) => {
  const fio = tls.connect({ host: '127.0.0.1', port: 443, servername: 'bancada.test', rejectUnauthorized: false }, () => {
    seguir(createHash('sha256').update(fio.getPeerX509Certificate().publicKey.export({ type: 'spki', format: 'der' })).digest('base64'));
    fio.destroy();
  });
  fio.on('error', falhar);
});
const chrome = spawn('google-chrome', ['--headless=new', '--remote-debugging-port=9333', `--ignore-certificate-errors-spki-list=${chave}`, '--no-first-run', '--disable-extensions',
  '--disable-background-networking', '--disable-component-update', '--host-resolver-rules=MAP *.bancada.test 127.0.0.1', `--user-data-dir=${mkdtempSync(join(tmpdir(), 'chrome-'))}`, 'about:blank'],
{ stdio: 'ignore' });
let endereco;
for (let i = 0; i < 240 && !endereco; i++) {
  await esperar(250);
  endereco = await fetch('http://127.0.0.1:9333/json/version').then(r => r.json()).then(r => r.webSocketDebuggerUrl, () => undefined);
}
if (!endereco) throw new Error('o Chrome não abriu');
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
export const pedir = (method, params = {}, sessionId) => new Promise((seguir, falhar) => {
  pendentes.set(++numero, { seguir, falhar });
  fio.send(JSON.stringify({ id: numero, method, params, sessionId }));
});
export const fechar = () => chrome.kill();

// o que o navegador conta de cada tela e de cada toque
const OLHO = `(() => {
  const m = window.__medidas = { fcp: 0, lcp: 0, travado: 0, maior: 0, pulo: 0, toque: 0, pulos: [] };
  const quem = e => e?.nodeType === 1 ? e.tagName.toLowerCase() + (e.getAttribute('aria-label') ? '[' + e.getAttribute('aria-label').slice(0, 30) + ']' : '') + '.' + String(e.className?.baseVal ?? e.className ?? '').slice(0, 50) : e?.nodeName;
  const olhar = (tipo, cada, mais) => new PerformanceObserver(l => l.getEntries().forEach(cada)).observe({ type: tipo, buffered: true, ...mais });
  olhar('paint', e => { if (e.name === 'first-contentful-paint') m.fcp = e.startTime; });
  olhar('largest-contentful-paint', e => { m.lcp = e.startTime; m.oque = (e.element?.tagName ?? '') + ' ' + (e.element?.className ?? '').toString().slice(0, 60) + ' ' + (e.url ?? '').slice(-60); });
  olhar('longtask', e => { m.travado += Math.max(0, e.duration - 50); m.maior = Math.max(m.maior, e.duration); });
  olhar('layout-shift', e => { if (e.hadRecentInput) return; m.pulo += e.value; m.pulos.push(Math.round(e.startTime) + ' ms ' + e.value.toFixed(3) + ': ' + (e.sources ?? []).slice(0, 3).map(s => quem(s.node) + ' y ' + Math.round(s.previousRect.y) + '>' + Math.round(s.currentRect.y) + ' h ' + Math.round(s.previousRect.height) + '>' + Math.round(s.currentRect.height)).join(' | ')); });
  olhar('event', e => { if (e.interactionId) m.toque = Math.max(m.toque, e.duration); }, { durationThreshold: 16 });
})()`;

/** Uma pessoa com o navegador dela: os cookies da sessão e um cache só seu. */
export async function navegadorDe(pessoa) {
  const { browserContextId } = await pedir('Target.createBrowserContext');
  if (pessoa) {
    await pedir('Storage.setCookies', { browserContextId, cookies: [...pessoa.cookies].map(([name, value]) => ({ name, value, url: `https://${pessoa.host}/`, path: '/', secure: true, httpOnly: true })) });
  }
  return browserContextId;
}
export const esquecer = browserContextId => pedir('Target.disposeBrowserContext', { browserContextId });

/** Uma aba, num aparelho: conta o que baixa e sabe esperar por um pedaço da tela e tocar nele. */
export class Aba {
  bytes = 0; js = 0; pedidos = 0; abertos = 0; ultimo = Date.now(); lista = []; comeco = 0;

  static async abrir(contexto, aparelho) {
    const aba = new Aba(), pedidos = new Map();
    aba.aparelho = aparelho;
    ({ targetId: aba.alvo } = await pedir('Target.createTarget', { url: 'about:blank', browserContextId: contexto }));
    ({ sessionId: aba.sessao } = await pedir('Target.attachToTarget', { targetId: aba.alvo, flatten: true }));
    ouvintes.set(aba.sessao, (metodo, p) => {
      if (!metodo.startsWith('Network.')) return;
      aba.ultimo = Date.now();
      if (metodo === 'Network.requestWillBeSent') { aba.comeco ||= p.timestamp; aba.pedidos++; aba.abertos++; pedidos.set(p.requestId, { tipo: p.type, url: p.request.url, quando: p.timestamp }); }
      if (metodo !== 'Network.loadingFinished' && metodo !== 'Network.loadingFailed') return;
      aba.abertos--;
      const pedido = pedidos.get(p.requestId);
      if (!p.encodedDataLength || !pedido) return;
      aba.bytes += p.encodedDataLength;
      if (pedido.tipo === 'Script') aba.js += p.encodedDataLength;
      const no = quando => Math.round((quando - aba.comeco) * 1000);
      aba.lista.push(`${no(pedido.quando)}-${no(p.timestamp)} ms ${Math.round(p.encodedDataLength / 1024)} KB ${pedido.url.replace(/^https:\/\/[^/]+/, '').slice(0, 90)}`);
    });
    await Promise.all([aba.na('Page.enable'), aba.na('Network.enable'), aba.na('Runtime.enable'),
      aba.na('Emulation.setDeviceMetricsOverride', { width: aparelho.largura, height: aparelho.altura, deviceScaleFactor: aparelho.escala, mobile: aparelho.movel }),
      aba.na('Emulation.setTouchEmulationEnabled', { enabled: aparelho.movel }),
      aba.na('Emulation.setCPUThrottlingRate', { rate: aparelho.freio }), aba.na('Network.emulateNetworkConditions', { offline: false, ...aparelho.rede }),
      aba.na('Page.addScriptToEvaluateOnNewDocument', { source: OLHO })]);
    return aba;
  }

  na(metodo, params) { return pedir(metodo, params, this.sessao); }
  async avaliar(expression) { return (await this.na('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true })).result.value; }

  /** Espera `condicao` (um seletor, ou uma expressão que começa com "(") e devolve quanto levou; nulo se não veio. */
  async ate(condicao, limite = 25_000) {
    const expressao = condicao.startsWith('(') ? `!!${condicao}` : `!!document.querySelector(${JSON.stringify(condicao)})`;
    for (const inicio = Date.now(); Date.now() - inicio < limite; await esperar(25)) if (await this.avaliar(expressao)) return Date.now() - inicio;
    return null;
  }

  /** Espera a rede ficar quieta. */
  async sossegar(quieta = 1200, limite = 25_000) {
    for (const inicio = Date.now(); Date.now() - inicio < limite && (this.abertos > 0 || Date.now() - this.ultimo < quieta);) await esperar(100);
  }

  /** Escreve num campo. */
  async escrever(seletor, texto) {
    await this.avaliar(`document.querySelector(${JSON.stringify(seletor)}).focus()`);
    await this.na('Input.insertText', { text: texto });
  }

  /** Toca no primeiro elemento do seletor como um dedo (ou o mouse) e conta até `pronto`: a resposta do toque, a espera e a trava. */
  async tocar(seletor, pronto) {
    if (await this.ate(seletor) === null) throw new Error(`não achei ${seletor}`);
    const { x, y } = JSON.parse(await this.avaliar(`(() => { const e = document.querySelector(${JSON.stringify(seletor)}); e.scrollIntoView({ block: 'center', behavior: 'instant' });
      const c = e.getBoundingClientRect(); Object.assign(window.__medidas, { travado: 0, maior: 0, toque: 0 }); return JSON.stringify({ x: c.x + c.width / 2, y: c.y + c.height / 2 }); })()`));
    await esperar(300);
    const inicio = Date.now();
    if (this.aparelho.movel) {
      await this.na('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y }] });
      await this.na('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
    } else {
      for (const type of ['mousePressed', 'mouseReleased']) await this.na('Input.dispatchMouseEvent', { type, x, y, button: 'left', clickCount: 1 });
    }
    if (await this.ate(pronto) === null) throw new Error(`toquei em ${seletor} e não veio ${pronto}`);
    const levou = Date.now() - inicio;
    await this.sossegar();
    const medidas = await this.medidas();
    return { 'resposta ao toque ms': medidas.toque, 'pronta ms': levou, 'travada ms': medidas.travado, 'maior trava ms': medidas.maior };
  }

  async medidas() { return JSON.parse(await this.avaliar('JSON.stringify(window.__medidas)')); }

  async fechar() { ouvintes.delete(this.sessao); await pedir('Target.closeTarget', { targetId: this.alvo }); }
}
