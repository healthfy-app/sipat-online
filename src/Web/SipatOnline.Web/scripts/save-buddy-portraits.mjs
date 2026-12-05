/**
 * Keeps the pictures the studio takes of the characters (src/learning/buddy/studio.ts) in src/learning/buddy/portraits.
 *
 * The studio is a page of the development server: it draws the characters with the 3D of the browser, exactly as the
 * stage shows them, and a page cannot write files. So it hands each picture to this, which runs beside it while the
 * pictures are taken and ends by itself when the last one is kept.
 *
 *   node scripts/save-buddy-portraits.mjs [--page https://ops.localhost:5188/studio.html] [--port 5196]
 *
 * It says the address to open. It answers only on this machine, only to a page of this machine, and only to who has
 * the key that is in that address.
 */
import { randomBytes } from 'node:crypto';
import { mkdir, readdir, rm, writeFile } from 'node:fs/promises';
import { createServer } from 'node:http';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { constants, crc32, deflateSync } from 'node:zlib';

const folder = join(dirname(fileURLToPath(import.meta.url)), '../src/learning/buddy/portraits');
const option = (name, otherwise) => { const at = process.argv.indexOf(`--${name}`); return at > 0 && process.argv[at + 1] ? process.argv[at + 1] : otherwise; };
const page = option('page', 'https://ops.localhost:5188/studio.html');
const port = Number(option('port', '5196'));
const key = randomBytes(18).toString('base64url');
const named = /^[a-z0-9-]+\.(png|json)$/;
// a page of this machine: its own name, or any name under .localhost
const local = /^https?:\/\/(localhost|127\.0\.0\.1|\[::1\]|[a-z0-9-]+(\.[a-z0-9-]+)*\.localhost)(:\d+)?$/;
const largest = 64 * 1024 * 1024;

const piece = (kind, data) => {
  const length = Buffer.alloc(4), sum = Buffer.alloc(4), body = Buffer.concat([Buffer.from(kind, 'latin1'), data]);
  length.writeUInt32BE(data.length);
  sum.writeUInt32BE(crc32(body));
  return Buffer.concat([length, body, sum]);
};

/**
 * A PNG of points given as red, green, blue and cover, row after row. Each row is written the way that leaves it
 * smallest, among the five a PNG knows, and what is clear carries no colour.
 */
function png(points, wide, tall) {
  for (let at = 0; at < points.length; at += 4) if (!points[at + 3]) points[at] = points[at + 1] = points[at + 2] = 0;
  const row = wide * 4;
  const lines = Buffer.alloc((row + 1) * tall);
  const tries = [0, 1, 2, 3, 4].map(() => Buffer.alloc(row));
  for (let y = 0; y < tall; y += 1) {
    const here = y * row, above = here - row;
    const weights = [0, 0, 0, 0, 0];
    for (let x = 0; x < row; x += 1) {
      const value = points[here + x], left = x >= 4 ? points[here + x - 4] : 0, up = y ? points[above + x] : 0, corner = y && x >= 4 ? points[above + x - 4] : 0;
      const guess = left + up - corner, toLeft = Math.abs(guess - left), toUp = Math.abs(guess - up), toCorner = Math.abs(guess - corner);
      const nearest = toLeft <= toUp && toLeft <= toCorner ? left : toUp <= toCorner ? up : corner;
      const written = [value, value - left, value - up, value - ((left + up) >> 1), value - nearest];
      for (let way = 0; way < 5; way += 1) {
        const byte = written[way] & 255;
        tries[way][x] = byte;
        weights[way] += byte < 128 ? byte : 256 - byte;
      }
    }
    const best = weights.indexOf(Math.min(...weights));
    lines[y * (row + 1)] = best;
    tries[best].copy(lines, y * (row + 1) + 1);
  }
  const packed = [constants.Z_DEFAULT_STRATEGY, constants.Z_FILTERED]
    .map(strategy => deflateSync(lines, { level: 9, memLevel: 9, strategy }))
    .reduce((smallest, other) => (other.length < smallest.length ? other : smallest));
  const head = Buffer.alloc(13);
  head.writeUInt32BE(wide, 0);
  head.writeUInt32BE(tall, 4);
  head.set([8, 6, 0, 0, 0], 8);
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), piece('IHDR', head), piece('IDAT', packed), piece('IEND', Buffer.alloc(0))]);
}

const read = request => new Promise((resolve, reject) => {
  const parts = [];
  let size = 0;
  request.on('data', part => {
    size += part.length;
    if (size > largest) { reject(new Error('too large')); request.destroy(); } else parts.push(part);
  });
  request.on('end', () => resolve(Buffer.concat(parts)));
  request.on('error', reject);
});

let kept = 0, weight = 0;
const keep = async (name, data) => {
  await mkdir(folder, { recursive: true });
  await writeFile(join(folder, name), data);
  kept += 1;
  weight += data.length;
  console.log(`  ${name}  ${(data.length / 1024).toFixed(1)} KB`);
};

const server = createServer(async (request, response) => {
  const origin = request.headers.origin ?? '';
  const answer = (status, text = '') => {
    response.writeHead(status, {
      'Content-Type': 'text/plain; charset=utf-8',
      ...(local.test(origin) ? { 'Access-Control-Allow-Origin': origin, Vary: 'Origin' } : {}),
    });
    response.end(text);
  };
  try {
    if (!local.test(origin)) { answer(403, 'not a page of this machine'); return; }
    if (request.method === 'OPTIONS') {
      response.writeHead(204, {
        'Access-Control-Allow-Origin': origin, Vary: 'Origin', 'Access-Control-Allow-Methods': 'POST', 'Access-Control-Allow-Headers': 'content-type',
        'Access-Control-Allow-Private-Network': 'true', 'Access-Control-Max-Age': '600',
      });
      response.end();
      return;
    }
    const asked = new URL(request.url ?? '/', 'http://127.0.0.1');
    if (request.method !== 'POST' || asked.searchParams.get('key') !== key) { answer(403, 'no key'); return; }
    const [, what, name = ''] = asked.pathname.split('/');
    const body = await read(request);

    if (what === 'clear' && !name) {
      // the pictures of before leave: a shape that is no longer in the catalog would stay behind
      for (const file of await readdir(folder).catch(() => [])) if (named.test(file)) await rm(join(folder, file));
      console.log('As fotos de antes saíram.');
      answer(200);
    } else if (what === 'pixels' && named.test(name) && name.endsWith('.png')) {
      const wide = Number(asked.searchParams.get('wide')), tall = Number(asked.searchParams.get('tall'));
      const sound = Number.isInteger(wide) && Number.isInteger(tall) && wide > 0 && tall > 0 && wide <= 4096 && tall <= 4096;
      if (!sound || body.length !== wide * tall * 4) { answer(400, 'points that do not fill the picture'); return; }
      await keep(name, png(body, wide, tall));
      answer(200);
    } else if (what === 'text' && name === 'retratos.json') {
      await keep(name, `${JSON.stringify(JSON.parse(body.toString('utf8')))}\n`);
      answer(200);
      // the list of the pictures is the last thing the studio hands over
      console.log(`\n${kept} arquivos, ${(weight / 1024).toFixed(0)} KB ao todo, em ${folder}`);
      server.close();
      server.closeAllConnections();
    } else answer(404, 'nothing here by that name');
  } catch (reason) {
    answer(500, reason instanceof Error ? reason.message : String(reason));
  }
});

server.listen(port, '127.0.0.1', () => {
  console.log('Esperando as fotos do estúdio. Com o servidor de desenvolvimento no ar, abra:\n');
  console.log(`  ${page}#to=http://127.0.0.1:${port}&key=${key}\n`);
  console.log('(Ctrl+C para desistir; termina sozinho quando a última foto chega.)\n');
});
