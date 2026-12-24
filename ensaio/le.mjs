// le.mjs <rótulo>: tudo que as rotas de leitura respondem a cada nível, com os logins feitos na versão antiga
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { Person, at, back, base, load, save } from './lib.mjs';
const label = process.argv[2]; const state = load('/tmp/estado.json'); const ids = state.ids;
const routes = root => fs.readFileSync(`${root}/tests/SipatOnline.IntegrationTests/Baselines/route-contract.txt`, 'utf8').split(/\r?\n/).filter(line => line.startsWith('GET ')).map(line => ({ path: line.split(' ')[1], input: line.split('in=')[1] ?? '' }));
const all = new Map([...routes('/tmp/antes'), ...routes('.')].map(route => [route.path, route]));
const [op, admin, bia, caio, demoAdmin, maria, gina] = state.people.map(back);
const inside = back(op.kept()); inside.name = 'operacao na empresa'; inside.headers = { 'X-Sipat-Company': ids.companyId };
const helping = back(gina.kept()); helping.name = 'parceira na empresa'; helping.headers = { 'X-Sipat-Company': ids.companyId };
const anyone = new Person('visitante', at('ensaio1')); const outside = new Person('visitante do site', at(''));
const known = path => ({ ...ids, id: /help\/support/.test(path) || /platform\/help/.test(path) ? ids.supportId : ids.helpId, language: 'pt', prize: 1, key: 'ensaio1', slot: 'logo', documentName: 'v1' });
const asked = { sipatEventId: ids.sipatEventId, rule: 'Everyone', chances: 'One', group: ids.group, sipatId: ids.sipatId };
const answers = {}; let skipped = 0; const calls = [];
for (const person of [op, inside, admin, bia, caio, demoAdmin, maria, gina, helping, anyone, outside]) for (const { path, input } of all.values()) {
  if (/openapi|antiforgery|platform\/docs/.test(path)) continue;
  const mine = known(path); let hole = false;
  const real = path.replace(/\{([a-zA-Z]+)[^}]*\}/g, (_, name) => { if (mine[name] === undefined) hole = true; return encodeURIComponent(mine[name]); });
  if (hole) { skipped++; continue; }
  const query = [...input.matchAll(/([a-zA-Z]+):Query:/g)].map(match => match[1]).filter(name => asked[name] !== undefined && /draws|chat/.test(path)).map(name => `${name}=${encodeURIComponent(asked[name])}`).join('&');
  calls.push(async () => {
    const answer = await person.get(real + (query ? `?${query}` : '')).catch(error => ({ status: 0, type: '', bytes: Buffer.alloc(0), text: String(error) }));
    answers[`${person.name} | ${path}`] = { status: answer.status, type: answer.type.split(';')[0], size: answer.bytes.length, ...(answer.json !== undefined ? { json: answer.json } : { hash: createHash('sha256').update(answer.bytes).digest('hex').slice(0, 16) }) };
  });
}
await Promise.all(Array.from({ length: 6 }, async () => { for (let call = calls.shift(); call; call = calls.shift()) await call(); }));
save(`/tmp/saida/leituras-${label}.json`, answers);
const tally = {}; for (const answer of Object.values(answers)) tally[answer.status] = (tally[answer.status] ?? 0) + 1;
console.log(`${label}: ${Object.keys(answers).length} leituras, ${skipped} sem dado para o endereço; respostas ${JSON.stringify(tally)}`);
for (const [name, answer] of Object.entries(answers)) if (answer.status >= 500 || answer.status === 0) console.log(`  ERRO ${answer.status} ${name} ${JSON.stringify(answer.json ?? '').slice(0, 200)}`);
