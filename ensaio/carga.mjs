// carga.mjs <rótulo>: tempo das leituras mais usadas, na mesma máquina e com os mesmos dados
import { back, load, save, at, Person } from './lib.mjs';
const state = load('/tmp/estado.json'); const [op, admin, bia, , demoAdmin, maria] = state.people.map(back); const ids = state.ids; const site = new Person('site', at(''));
const jobs = [[maria, '/api/learning/home'], [maria, '/api/learning/ranking'], [bia, `/api/learning/tracks/${ids.trackId}`], [bia, `/api/learning/tracks/${ids.trackId}/activities`], [bia, '/api/identity/session'], [bia, '/api/tenant/branding'], [bia, '/api/chat/state'],
  [demoAdmin, '/api/admin/learning/participation'], [demoAdmin, '/api/admin/sipats'], [demoAdmin, '/api/admin/users/participants'], [demoAdmin, '/api/admin/sipat-catalog'], [op, '/api/platform/dashboard'], [op, '/api/platform/companies'], [op, '/api/platform/catalog/courses'], [op, '/api/platform/catalog/videos'], [op, '/health/ready'], [site, '/']];
const rows = {};
for (const [person, path] of jobs) {
  for (let i = 0; i < 5; i++) await person.get(path);
  const times = []; let left = 80; let size = 0; let failed = 0;
  await Promise.all(Array.from({ length: 8 }, async () => { while (left-- > 0) { const begin = performance.now(); const answer = await person.get(path); times.push(performance.now() - begin); size = answer.bytes.length; if (answer.status >= 400) failed++; } }));
  times.sort((x, y) => x - y); rows[path.replace(ids.trackId, '{dia}')] = { p50: +times[40].toFixed(1), p95: +times[76].toFixed(1), kb: +(size / 1024).toFixed(1), falhas: failed };
}
save(`/tmp/saida/carga-${process.argv[2]}.json`, rows);
let before; try { before = process.argv[2] === 'antes' ? null : load('/tmp/saida/carga-antes.json'); } catch { before = null; }
for (const [path, row] of Object.entries(rows)) console.log(`${path.padEnd(46)} p50 ${before ? `${before[path]?.p50} → ` : ''}${row.p50} ms, p95 ${before ? `${before[path]?.p95} → ` : ''}${row.p95} ms, ${before ? `${before[path]?.kb} → ` : ''}${row.kb} KB${row.falhas ? `, ${row.falhas} FALHAS` : ''}`);
