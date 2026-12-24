import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import { spawn } from 'node:child_process';
import { sleep } from './lib.mjs';
export async function openChrome() {
  const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'ensaio-chrome-'));
  const chrome = spawn('google-chrome', ['--headless=new', '--no-sandbox', '--disable-gpu', '--remote-debugging-port=0', `--user-data-dir=${profile}`, '--no-first-run', '--disable-extensions', '--hide-scrollbars',
    '--ignore-certificate-errors', '--allow-running-insecure-content', '--autoplay-policy=no-user-gesture-required', '--disable-features=AutoupgradeMixedContent,HttpsUpgrades,HttpsFirstBalancedModeAutoEnable', '--lang=pt-BR', 'about:blank'], { stdio: ['ignore', 'ignore', 'pipe'] });
  const address = await new Promise((ok, no) => { let text = ''; chrome.stderr.on('data', data => { text += data; const found = /ws:\/\/\S+/.exec(text); if (found) ok(found[0]); }); chrome.on('exit', code => no(new Error(`o Chrome saiu (${code}): ${text.slice(-400)}`))); });
  const socket = new WebSocket(address); await new Promise(ok => { socket.onopen = ok; });
  let next = 0; const waiting = new Map(); const listeners = new Map();
  socket.onmessage = message => { const data = JSON.parse(message.data); if (data.id) { waiting.get(data.id)?.(data); waiting.delete(data.id); } else listeners.get(data.sessionId)?.(data); };
  const send = (method, params = {}, sessionId) => new Promise((ok, no) => { const id = ++next; waiting.set(id, data => data.error ? no(new Error(`${method}: ${data.error.message}`)) : ok(data.result)); socket.send(JSON.stringify({ id, method, params, sessionId })); });
  return { send, listeners, close: () => { socket.close(); chrome.kill(); } };
}
/** Uma aba com os cookies de uma pessoa, no tamanho pedido; guarda erros, recusas e avisos de segurança. */
export async function openTab(browser, person, { width, height, phone }) {
  const { browserContextId } = await browser.send('Target.createBrowserContext', {});
  const { targetId } = await browser.send('Target.createTarget', { url: 'about:blank', browserContextId, width, height });
  const { sessionId } = await browser.send('Target.attachToTarget', { targetId, flatten: true });
  const send = (method, params) => browser.send(method, params, sessionId); let seen = []; let open = new Set(); let last = Date.now();
  browser.listeners.set(sessionId, event => {
    const p = event.params;
    if (event.method === 'Network.requestWillBeSent') { open.add(p.requestId); last = Date.now(); }
    if (event.method === 'Network.loadingFinished' || event.method === 'Network.loadingFailed') { open.delete(p.requestId); last = Date.now(); }
    if (event.method === 'Network.loadingFailed' && !p.canceled) seen.push(`falhou: ${p.errorText} ${p.type}`);
    if (event.method === 'Network.responseReceived' && p.response.status >= 400) seen.push(`${p.response.status} ${new URL(p.response.url).pathname}`);
    if (event.method === 'Runtime.exceptionThrown') seen.push(`exceção: ${(p.exceptionDetails.exception?.description ?? p.exceptionDetails.text).split('\n')[0]}`);
    if (event.method === 'Runtime.consoleAPICalled' && p.type === 'error') seen.push(`console: ${p.args.map(arg => arg.value ?? arg.description ?? '').join(' ').slice(0, 160)}`);
    if (event.method === 'Log.entryAdded' && p.entry.level === 'error' && p.entry.source !== 'network') seen.push(`${p.entry.source}: ${p.entry.text.slice(0, 200)}`);
  });
  for (const domain of ['Page', 'Runtime', 'Log', 'Network']) await send(`${domain}.enable`);
  await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: !!phone });
  if (phone) { await send('Emulation.setTouchEmulationEnabled', { enabled: true }); await send('Emulation.setUserAgentOverride', { userAgent: 'Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/148.0.0.0 Mobile Safari/537.36' }); }
  await send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] });
  await send('Emulation.setTimezoneOverride', { timezoneId: 'America/Sao_Paulo' });
  const cookies = Object.entries(person.jar ?? {}).map(([name, value]) => ({ name, value, url: person.origin, path: '/', secure: true, httpOnly: true, sameSite: 'Lax' }));
  if (cookies.length) await send('Network.setCookies', { cookies });
  const run = async expression => { const answer = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true }); if (answer.exceptionDetails) throw new Error(answer.exceptionDetails.exception?.description ?? answer.exceptionDetails.text); return answer.result.value; };
  const calm = async (most = 12000) => { const begin = Date.now(); await sleep(500); while (Date.now() - begin < most && (open.size > 0 || Date.now() - last < 700)) await sleep(100); await sleep(350); };
  return { send, run, calm, take: () => { const all = [...new Set(seen)]; seen = []; return all; }, go: async url => { open = new Set(); last = Date.now(); await send('Page.navigate', { url }); await calm(); },
    shot: async file => { const { data } = await send('Page.captureScreenshot', { format: 'png' }); fs.writeFileSync(file, Buffer.from(data, 'base64')); }, close: () => browser.send('Target.disposeBrowserContext', { browserContextId }) };
}
