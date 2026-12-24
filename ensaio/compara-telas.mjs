// compara-telas.mjs <antes> <depois>: texto e desenho de cada tela, uma versão contra a outra
import fs from 'node:fs'; import { load } from './lib.mjs'; import { openChrome, openTab } from './chrome.mjs';
const [la, lb] = process.argv.slice(2); const a = load(`/tmp/saida/telas-${la}.json`), b = load(`/tmp/saida/telas-${lb}.json`);
const browser = await openChrome(); const tab = await openTab(browser, { origin: 'https://x.test', jar: {} }, { width: 800, height: 600 });
const lines = text => text.split('\n').map(line => line.trim()).filter(Boolean); let same = 0; const result = [];
for (const name of Object.keys(a)) {
  if (!b[name]) continue; const [fa, fb] = [la, lb].map(label => `/tmp/saida/telas-${label}/${name}.png`); let part = null;
  if (fs.existsSync(fa) && fs.existsSync(fb)) {
    const [pa, pb] = [fa, fb].map(file => fs.readFileSync(file).toString('base64'));
    if (pa === pb) part = 0; else part = await tab.run(`(async () => { const read = async d => { const i = new Image(); i.src = 'data:image/png;base64,' + d; await i.decode(); const c = new OffscreenCanvas(i.width, i.height).getContext('2d'); c.drawImage(i, 0, 0); return c.getImageData(0, 0, i.width, i.height).data; }; const [x, y] = [await read('${pa}'), await read('${pb}')]; let n = 0; for (let i = 0; i < x.length; i += 4) if (Math.abs(x[i] - y[i]) + Math.abs(x[i + 1] - y[i + 1]) + Math.abs(x[i + 2] - y[i + 2]) > 36) n++; return n / (x.length / 4); })()`);
  }
  const ta = lines(a[name].text), tb = lines(b[name].text); const gone = ta.filter(line => !tb.includes(line)), came = tb.filter(line => !ta.includes(line));
  if (!gone.length && !came.length && (part ?? 0) < 0.001 && a[name].end === b[name].end) { same++; continue; }
  result.push([part ?? 0, `${name}: ${((part ?? 0) * 100).toFixed(2)}% do desenho${a[name].end !== b[name].end ? `, endereço ${a[name].end} → ${b[name].end}` : ''}${gone.length ? ` | saiu: ${gone.slice(0, 5).join(' / ').slice(0, 220)}` : ''}${came.length ? ` | entrou: ${came.slice(0, 5).join(' / ').slice(0, 220)}` : ''}`]);
}
browser.close(); console.log(`${same} telas iguais, ${result.length} com alguma diferença`); for (const [, line] of result.sort((x, y) => y[0] - x[0])) console.log(line); process.exit(0);
