// Compresses the built front-end while the image is made, so that a phone gets the smallest file there is and the VM
// spends nothing on it: node pack.mjs <dist> <where the brotli copies go>. The brotli copies keep the names of the
// originals, in a folder of their own (nginx picks the folder: see https.conf); the gzip ones stand beside them, as
// gzip_static looks for them.
import { mkdir, readdir, readFile, writeFile } from 'node:fs/promises';
import { dirname, extname, join } from 'node:path';
import { promisify } from 'node:util';
import { brotliCompress, constants, gzip } from 'node:zlib';

const [from, to] = process.argv.slice(2);
// the same endings the location of https.conf answers for: each file of these kinds has both copies
const kinds = new Set(['.js', '.css', '.svg', '.glb', '.buddy', '.wasm', '.task']);
const { BROTLI_PARAM_LGWIN, BROTLI_PARAM_QUALITY, BROTLI_PARAM_SIZE_HINT } = constants;

const files = (await readdir(join(from, 'assets'))).map(name => join('assets', name)).filter(name => kinds.has(extname(name)));
let before = 0, after = 0;
await Promise.all(files.map(async name => {
  const whole = await readFile(join(from, name));
  const [small, plain] = await Promise.all([
    promisify(brotliCompress)(whole, { params: { [BROTLI_PARAM_QUALITY]: 11, [BROTLI_PARAM_LGWIN]: 22, [BROTLI_PARAM_SIZE_HINT]: whole.length } }),
    promisify(gzip)(whole, { level: 9 }),
  ]);
  await mkdir(dirname(join(to, name)), { recursive: true });
  await Promise.all([writeFile(join(to, name), small), writeFile(join(from, `${name}.gz`), plain)]);
  before += whole.length;
  after += small.length;
}));
if (!files.length) throw new Error(`nothing to compress in ${from}/assets`);
console.log(`${files.length} files: ${Math.round(before / 1024)} KB, ${Math.round(after / 1024)} KB in brotli`);
