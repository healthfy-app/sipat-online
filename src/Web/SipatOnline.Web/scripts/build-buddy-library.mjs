/**
 * Builds the library of characters (src/learning/buddy/library) from the pieces modelled in Blender:
 *
 *   node scripts/build-buddy-library.mjs <folder with pecas.bin and tracos.json>
 *
 * A character is put together when it is shown (assembly.ts), and each choice of a person is a file: who sees somebody
 * downloads that somebody, and going from one hair to another downloads one hair.
 *
 *   base.buddy            the skin of the head, the hard hat and the small things that are the same on anybody
 *   shape-<shape>.buddy   how much that shape of face is apart from the plain one, in every direction
 *   eyes-, brows-, nose-, mouth-, ears-, hair-, beard-, glasses-, outfit-<choice>.buddy
 *   extras-<hair>.buddy   what is fitted to that hair: bands, headphones, a flower, an eye patch
 *   marks.buddy           freckles, wrinkles, scars
 *
 * No piece has a colour: each vertex says what it is painted with, and the colours come from the choices of the person
 * and from the company (paints.ts). The logo of the company is of no file either: here a patch is laid where it goes, on
 * the hard hat, on the badge and on the chest, and what the source has drawn there is left out.
 *
 * `movimentos.glb`, the skeleton and its animations, is not made here.
 */
import { mkdirSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { cleanBadge, dropPatch } from './buddy-library/logoPatches.mjs';
import { inOrder, packFile, packMask, packMesh, packShape } from './buddy-library/pack.mjs';
import { numbersOf, paintNumber, repaint } from './buddy-library/paints.mjs';
import { openSource } from './buddy-library/source.mjs';
import { without } from './buddy-library/surface.mjs';

const [folder] = process.argv.slice(2);
if (!folder) throw new Error('say where the pieces are: node scripts/build-buddy-library.mjs <folder>');
const source = openSource(folder);
const numbers = numbersOf(source.paints);
const library = fileURLToPath(new URL('../src/learning/buddy/library/', import.meta.url));

const kindOf = name => ({ '~': 'glass', '^': 'eye' })[name.at(-1)] ?? 'solid';
const read = name => repaint(source.piece(name), numbers, name);
const mesh = (name, from) => packMesh({ name, kind: kindOf(from), piece: read(from) });
/** the pieces of the source that begin with this name: the piece itself, its glass or its eyes */
const all = (name, from) => [from, `${from}~`, `${from}^`].filter(source.has).map(one => mesh(name, one));

const files = new Map();
const put = (file, ...pieces) => files.set(file, [...(files.get(file) ?? []), ...pieces.flat()]);
const choicesOf = field => [...new Set(source.names.filter(name => name.startsWith(`${field}/`)).map(name => name.split('/')[1].replace(/[~^]$/, '')))];

const skin = source.piece('pele'), skinOrder = inOrder(skin).order;
const mask = (name, from) => (source.has(from) ? [packMask(name, source.mask(from), skinOrder)] : []);

put('base', all('skin', 'pele'), packShape('head', source.shape('formato/suave').radius));
const hat = read('capacete');
const sticker = dropPatch(hat, { middle: [0, 2.03, 0], towards: [0, 0, -1], wide: 0.52, tall: 0.215 });
put('base', packMesh({ name: 'hat', kind: 'solid', piece: hat }), packMesh({ name: 'hat', kind: 'sticker', piece: sticker.patch, aspect: sticker.aspect }));
for (const [name, from] of [['aparelho', 'aparelho'], ['lapis', 'lapis'], ['curativo', 'curativo']]) put('base', all(name, from));
for (const earring of ['argolas', 'pontinhos', 'gotas', 'alargador']) for (const side of [-1, 1]) put('base', all(`${earring}/${side}`, `${earring}/${side}`));

for (const shape of choicesOf('formato')) if (shape !== 'suave') put(`shape-${shape}`, packShape('apart', source.shape(`formato/${shape}`).apart));
for (const [field, from] of [['eyes', 'olhos'], ['brows', 'sobrancelhas'], ['mouth', 'boca']]) {
  for (const choice of choicesOf(from)) put(`${field}-${choice}`, all(field, `${from}/${choice}`));
}
for (const choice of choicesOf('nariz')) {
  put(`nose-${choice}`, all('nose', `nariz/${choice}`), ...['argola-nariz', 'septo', 'pontinho-nariz'].map(piercing => all(piercing, `${piercing}/${choice}`)));
}
for (const choice of choicesOf('orelhas')) put(`ears-${choice}`, ...[-1, 1].map(side => all(`${side}`, `orelhas/${choice}/${side}`)));
for (const mark of choicesOf('marcas')) put('marks', all(mark, `marcas/${mark}`));
for (const [field, from] of [['hair', 'cabelo'], ['beard', 'barba']]) {
  for (const choice of choicesOf(from)) put(`${field}-${choice}`, all(field, `${from}/${choice}`), mask(field, `${from}/${choice}/pele`));
}
for (const glasses of source.names.filter(name => /^oculos-[a-z]+$/.test(name))) {
  put(`glasses-${glasses.slice('oculos-'.length)}`, all('front', glasses), ...[-1, 1].map(side => all(`${side}`, `${glasses}/${side}`)));
}
const fitted = ['tiara', 'faixa', 'quipa', 'headset', 'abafador', 'laco', 'flor', 'presilhas', 'implante', 'tapa-olho'];
for (const extra of fitted) for (const hair of choicesOf(extra)) put(`extras-${hair}`, all(extra, `${extra}/${hair}`));

/** where the logo goes on the clothes that have no badge, and what the source has drawn there */
const chests = {
  treino: { middle: [0.136, 0.985, 0.25], wide: 0.13, tall: 0.09 }, moletom: { middle: [0.15, 0.99, 0.26], wide: 0.13, tall: 0.09 },
  macacao: { middle: [0, 0.838, 0.35], wide: 0.17, tall: 0.1 },
};
const print = new Set(['#3880C3', '#FCB315', '#ED1F24', '#7BC142'].map(name => source.paints.indexOf(name)));
const badged = ['escritorio', 'fabrica', 'jaleco'];
for (const outfit of choicesOf('corpo')) {
  let piece = source.piece(`corpo/${outfit}`), logo = null;
  if (chests[outfit]) {
    const { paint } = piece;
    piece = without(piece, corners => corners.every(corner => print.has(paint[corner * 4])));
    logo = dropPatch(piece, chests[outfit]);
  } else if (badged.includes(outfit)) {
    const { paint } = piece, card = source.paints.indexOf('cracha');
    ({ piece, ...logo } = cleanBadge(piece, vertex => paint[vertex * 4] === card));
  }
  put(`outfit-${outfit}`, packMesh({ name: 'outfit', kind: 'solid', piece: repaint(piece, numbers, outfit) }), logo ? packMesh({ name: 'outfit', kind: badged.includes(outfit) ? 'card' : 'sticker', piece: logo.patch, aspect: logo.aspect }) : []);
}

mkdirSync(library, { recursive: true });
for (const old of readdirSync(library)) if (old.endsWith('.buddy')) rmSync(join(library, old));
let total = 0;
for (const [name, pieces] of files) {
  const bytes = packFile(pieces);
  total += bytes.length;
  writeFileSync(join(library, `${name}.buddy`), bytes);
}
console.log(`${files.size} files, ${(total / 1024 / 1024).toFixed(1)} MB before they are squeezed; ${paintNumber('muzzle') + 1} paints`);
