// compara.mjs <antes> <depois>: o que mudou de resposta entre as duas versões, sem o que só é relógio, link assinado ou token
import { load } from './lib.mjs';
const [a, b] = process.argv.slice(2).map(label => load(`/tmp/saida/leituras-${label}.json`));
const clock = value => typeof value === 'string' && /^\d{4}-\d\d-\d\dT/.test(value) ? Date.parse(value) : null;
const plain = value => typeof value === 'string' ? value.replace(/([?&])(X-Amz-[A-Za-z]+|token|exp|sig|t)=[^&"]*/g, '$1$2=').replace(/v=\d+/g, 'v=') : value;
const walk = (x, y, path, out) => {
  if (out.length > 400) return;
  if (Array.isArray(x) && Array.isArray(y)) { if (x.length !== y.length) out.push(`${path}: ${x.length} itens → ${y.length}`); for (let i = 0; i < Math.min(x.length, y.length); i++) walk(x[i], y[i], `${path}[]`, out); return; }
  if (x && y && typeof x === 'object' && typeof y === 'object') { for (const name of new Set([...Object.keys(x), ...Object.keys(y)])) { if (!(name in y)) out.push(`${path}.${name}: sumiu (era ${JSON.stringify(x[name])?.slice(0, 60)})`); else if (!(name in x)) out.push(`${path}.${name}: novo (${JSON.stringify(y[name])?.slice(0, 60)})`); else walk(x[name], y[name], `${path}.${name}`, out); } return; }
  if (path.endsWith('.traceId')) return;
  if (plain(x) === plain(y)) return; const p = clock(x), q = clock(y); if (p && q && Math.abs(p - q) < 3 * 3600e3) return;
  out.push(`${path}: ${JSON.stringify(x)?.slice(0, 70)} → ${JSON.stringify(y)?.slice(0, 70)}`);
};
let same = 0; const statuses = [], bodies = new Map();
for (const name of new Set([...Object.keys(a), ...Object.keys(b)])) {
  const x = a[name], y = b[name]; if (!x || !y) continue;
  if (x.status !== y.status) { statuses.push(`${name}: ${x.status} → ${y.status} ${JSON.stringify(y.json?.detail ?? y.json?.title ?? '')}`); continue; }
  const out = []; if (x.json !== undefined || y.json !== undefined) walk(x.json, y.json, '', out); else if (x.type !== y.type || (x.hash !== y.hash && !/pdf|zip/.test(x.type))) out.push(`arquivo ${x.type} ${x.size} → ${y.type} ${y.size}`);
  if (!out.length) { same++; continue; }
  for (const line of new Set(out.map(item => `${name.split(' | ')[1]} ${item}`))) { const who = name.split(' | ')[0]; bodies.set(line, [...(bodies.get(line) ?? []), who]); }
}
console.log(`${same} respostas iguais, ${statuses.length} com outro código, ${bodies.size} diferenças de conteúdo`);
console.log('--- outro código'); for (const line of statuses) console.log(line.slice(0, 260));
console.log('--- conteúdo'); const seen = new Map(); for (const [line, who] of bodies) { const route = line.split(' ')[0]; const n = (seen.get(route) ?? 0) + 1; seen.set(route, n); if (n <= 6) console.log(`${line.slice(0, 260)}  (${who.length > 2 ? `${who.length} níveis` : who.join(', ')})`); }
for (const [route, n] of seen) if (n > 6) console.log(`${route}: mais ${n - 6}`);
