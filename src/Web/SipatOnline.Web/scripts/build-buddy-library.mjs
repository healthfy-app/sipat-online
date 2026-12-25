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
 * What is made is what the app has to choose from (src/learning/buddy/traits): a piece that is in none of its lists, here
 * is no file.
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
import { numbersOf, repaint } from './buddy-library/paints.mjs';
import { openSource } from './buddy-library/source.mjs';
import { without } from './buddy-library/surface.mjs';
import { beards, brows, ears, eyes, marks, mouths, noses, shapes } from '../src/learning/buddy/traits/face.ts';
import { hairs } from '../src/learning/buddy/traits/hairs.ts';
import { outfits } from '../src/learning/buddy/traits/outfits.ts';
import { bands, earrings, glasses, hearing, ornaments, pencils, piercings, plasters } from '../src/learning/buddy/traits/worn.ts';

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
/** a choice that is to have nothing there (no beard, no hair) has nothing to put, and no file */
function put(file, ...pieces) {
  if (pieces.flat().length) files.set(file, [...(files.get(file) ?? []), ...pieces.flat()]);
}
/** what is worn on the head, by what its form depends on (choice.ts) */
const worn = fits => [...earrings, ...piercings, ...bands, ...ornaments, ...hearing, ...pencils, ...plasters, ...glasses].filter(item => item.fits === fits).map(item => item.id);

const skin = source.piece('pele'), skinOrder = inOrder(skin).order;
const mask = (name, from) => (source.has(from) ? [packMask(name, source.mask(from), skinOrder)] : []);

put('base', all('skin', 'pele'), packShape('head', source.shape('formato/suave').radius));
const hat = read('capacete');
const sticker = dropPatch(hat, { middle: [0, 2.03, 0], towards: [0, 0, -1], wide: 0.52, tall: 0.215 });
put('base', packMesh({ name: 'hat', kind: 'solid', piece: hat }), packMesh({ name: 'hat', kind: 'sticker', piece: sticker.patch, aspect: sticker.aspect }));
for (const item of worn('itself')) put('base', all(item, item));
for (const item of worn('side')) for (const side of [-1, 1]) put('base', all(`${item}/${side}`, `${item}/${side}`));

for (const { id } of shapes) if (id !== 'suave') put(`shape-${id}`, packShape('apart', source.shape(`formato/${id}`).apart));
for (const [field, from, list] of [['eyes', 'olhos', eyes], ['brows', 'sobrancelhas', brows], ['mouth', 'boca', mouths]]) {
  for (const { id } of list) put(`${field}-${id}`, all(field, `${from}/${id}`));
}
for (const { id } of noses) put(`nose-${id}`, all('nose', `nariz/${id}`), ...worn('nose').map(piercing => all(piercing, `${piercing}/${id}`)));
for (const { id } of ears) put(`ears-${id}`, ...[-1, 1].map(side => all(`${side}`, `orelhas/${id}/${side}`)));
for (const { id } of marks) put('marks', all(id, `marcas/${id}`));
for (const [field, from, list] of [['hair', 'cabelo', hairs], ['beard', 'barba', beards]]) {
  for (const { id } of list) put(`${field}-${id}`, all(field, `${from}/${id}`), mask(field, `${from}/${id}/pele`));
}
for (const id of worn('temples')) put(`glasses-${id}`, all('front', `oculos-${id}`), ...[-1, 1].map(side => all(`${side}`, `oculos-${id}/${side}`)));
for (const item of worn('hair')) for (const { id } of hairs) put(`extras-${id}`, all(item, `${item}/${id}`));

/** where the logo goes on the clothes that have no badge, and what the source has drawn there */
const chests = {
  treino: { middle: [0.136, 0.985, 0.25], wide: 0.13, tall: 0.09 }, moletom: { middle: [0.15, 0.99, 0.26], wide: 0.13, tall: 0.09 },
  macacao: { middle: [0, 0.838, 0.35], wide: 0.17, tall: 0.1 },
};
const print = new Set(['#3880C3', '#FCB315', '#ED1F24', '#7BC142'].map(name => source.paints.indexOf(name)));
const badged = ['escritorio', 'fabrica', 'jaleco'];
for (const { id: outfit } of outfits) {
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
console.log(`${files.size} files, ${(total / 1024 / 1024).toFixed(1)} MB before they are squeezed`);
