/**
 * Builds the library of characters (src/learning/buddy/library) from the pieces modelled in Blender:
 *
 *   node scripts/build-buddy-library.mjs <folder with pecas.bin and tracos.json> [the files to make again, when not all]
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
 * What comes from the source is put right on the way (buddy-library/): the hands are others (hands.mjs), the noses lie on
 * the skin (noses.mjs), the cloth is ironed and its hems and stripes are clean (cloth.mjs, hems.mjs, stripes.mjs), the
 * braids start on the head (roots.mjs), each hair knows which way it goes (strands.mjs), and each vertex how much of the
 * light what is around it keeps away (shade.mjs).
 *
 * `movimentos.glb`, the skeleton and its animations, is not made here.
 */
import { mkdirSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { availableParallelism } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isMainThread, parentPort, Worker, workerData } from 'node:worker_threads';
import { ironedClothes } from './buddy-library/cloth.mjs';
import { armsOf, handsOf } from './buddy-library/hands.mjs';
import { joined } from './buddy-library/hems.mjs';
import { cleanBadge, dropPatch } from './buddy-library/logoPatches.mjs';
import { nearer, noseOf, onNose } from './buddy-library/noses.mjs';
import { inOrder, packFile, packMask, packMesh, packShape } from './buddy-library/pack.mjs';
import { numbersOf, repaint } from './buddy-library/paints.mjs';
import { following, rooted } from './buddy-library/roots.mjs';
import { castOn, shaded } from './buddy-library/shade.mjs';
import { openSource } from './buddy-library/source.mjs';
import { stranded } from './buddy-library/strands.mjs';
import { striped, withoutStripes } from './buddy-library/stripes.mjs';
import { bodiesOf, without } from './buddy-library/surface.mjs';
import { paintOrder } from '../src/learning/buddy/body/paintOrder.ts';
import { beards, brows, ears, eyes, marks, mouths, noses, shapes } from '../src/learning/buddy/traits/face.ts';
import { hairs } from '../src/learning/buddy/traits/hairs.ts';
import { outfits } from '../src/learning/buddy/traits/outfits.ts';
import { bands, earrings, glasses, hearing, ornaments, pencils, piercings, plasters } from '../src/learning/buddy/traits/worn.ts';

const [folder, ...only] = isMainThread ? process.argv.slice(2) : workerData.said;
if (!folder) throw new Error('say where the pieces are: node scripts/build-buddy-library.mjs <folder>');
const source = openSource(folder);
const numbers = numbersOf(source.paints);
const library = fileURLToPath(new URL('../src/learning/buddy/library/', import.meta.url));

const skin = source.piece('pele'), skinOrder = inOrder(skin).order;
/** what is put right on the way: locks that were cut straight across, an implant that has to lie on a bare head, and the noses, with what is worn on them */
const mended = new Map([
  ...['nago-coque', 'boxeadora', 'meio-preso'].map(id => [`cabelo/${id}`, piece => rooted(piece)]),
  ['cabelo/nago-solto', piece => rooted(piece, 1.475)],
  ...hairs.filter(hair => hair.bare).map(({ id }) => [`implante/${id}`, piece => following(piece, 1.66, 1.88)]),
  ...noses.flatMap(({ id }) => [[`nariz/${id}`, piece => noseOf(id, skin, piece)], ...piercings.filter(item => item.fits === 'nose').map(item => [`${item.id}/${id}`, piece => onNose(item.id, id, skin, piece)])]),
  ...glasses.flatMap(({ id }) => ['', '~', '/-1', '/1'].map(part => [`oculos-${id}${part}`, nearer])),
]);

const kindOf = name => ({ '~': 'glass', '^': 'eye' })[name.at(-1)] ?? 'solid';
const read = name => repaint(mended.get(name)?.(source.piece(name)) ?? source.piece(name), numbers, name);

/** a beard grows down and out; hair that is tied goes to what ties it, on its own side of the head; the rest says by its form which way it goes */
const down = ([x, , z]) => [x * 0.3, -1, z * 0.3];
function combing(name, piece) {
  if (name.startsWith('barba/')) return { towards: down, trust: 0.12 };
  const tie = source.paints.indexOf('faixa'), { paint } = source.piece(name);
  const ties = bodiesOf(piece).filter(([[vertex]]) => paint[vertex * 4] === tie).map(triangles => {
    const vertices = [...new Set(triangles.flat())];
    return [0, 1, 2].map(axis => vertices.reduce((sum, vertex) => sum + piece.position[vertex * 3 + axis], 0) / vertices.length);
  }).filter(([x, y, z]) => Math.hypot(x, y - 1.72, z) < 0.62);
  if (!ties.length) return { trust: /nago/.test(name) ? 0.1 : 1 };
  const near = ([x, y, z]) => ties.reduce((best, there) => (Math.hypot(there[0] - x, there[1] - y, there[2] - z) < Math.hypot(best[0] - x, best[1] - y, best[2] - z) ? there : best));
  return { towards: here => { const there = near(here); return [0, 1, 2].map(axis => there[axis] - here[axis]); }, trust: /nago/.test(name) ? 0.05 : 0.5 };
}
/** hair that is not coily shows its threads; coily hair is matt, and says it by how rough it is */
const coily = piece => piece.finish[0] > 184;
/** a nose, an ear, a lip or a scar is skin too: the light goes into it as into the rest of the face, and it is no other colour than the face is */
const flesh = new Set(['skin', 'blush', 'lip', 'freckle', 'mole', 'pale', 'birthmark', 'scar'].map(name => paintOrder.indexOf(name)));
const asSkin = piece => ({ ...piece, finish: piece.finish.map((value, at) => (at % 4 === 3 && flesh.has(piece.paint[at - 3]) ? value | 16 : value)) });
/** how far around it each thing looks for what keeps the light away: hair, among its locks; the rest, not at all */
const made = name => {
  const piece = read(name), kind = name.split('/')[0];
  if (kindOf(name) !== 'solid') return piece;
  if (kind === 'sobrancelhas') return stranded(piece);
  if (['nariz', 'orelhas', 'boca', 'marcas'].includes(kind)) return asSkin(piece);
  if (kind === 'cabelo' || kind === 'barba') return shaded(coily(piece) ? piece : stranded(piece, combing(name, piece)), { beside: [skin], reach: kind === 'cabelo' ? 0.2 : 0.1, kept: 0.55 });
  return piece;
};
const round = name => /^(pele|cabelo|barba|orelhas|nariz)(\/|$)/.test(name) && kindOf(name) === 'solid';
const mesh = (name, from) => packMesh({ name, kind: kindOf(from), piece: made(from), round: round(from) });
/** the pieces of the source that begin with this name: the piece itself, its glass or its eyes */
const all = (name, from) => [from, `${from}~`, `${from}^`].filter(source.has).map(one => mesh(name, one));

const files = new Map();
/** what goes in a file is only made when its turn comes, and not always by who asks for it (at the end) */
const put = (file, make) => files.set(file, [...(files.get(file) ?? []), make]);
/** what is worn on the head, by what its form depends on (choice.ts) */
const worn = fits => [...earrings, ...piercings, ...bands, ...ornaments, ...hearing, ...pencils, ...plasters, ...glasses].filter(item => item.fits === fits).map(item => item.id);

const mask = (name, from) => (source.has(from) ? [packMask(name, source.mask(from), skinOrder)] : []);
/** how much a piece keeps the light from the skin around it */
const cast = (name, piece, reach) => packMask(name, castOn(skin, piece, { reach }), skinOrder, 'shade');

/** the hands, on the forearms of the skeleton (rig.ts), right and left: the same with any clothes; and the arms, for who wears short sleeves */
const arms = [[8, 9], [4, 5]], hands = handsOf(paintOrder.indexOf('skin'), arms), bareArms = armsOf(paintOrder.indexOf('skin'), arms), handsOrder = inOrder(hands).order;
put('base', () => [all('skin', 'pele'), packMesh({ name: 'hands', kind: 'solid', piece: shaded(hands, { reach: 0.05, kept: 1, floor: 0.3 }) }), packShape('head', source.shape('formato/suave').radius)]);

const hat = read('capacete');
put('base', () => {
  const sticker = dropPatch(hat, { middle: [0, 2.05, 0], towards: [0, 0, -1], wide: 0.52, tall: 0.262 });
  return [cast('hat', hat, 0.2), packMesh({ name: 'hat', kind: 'solid', piece: shaded(hat, { reach: 0.2, kept: 1 }), round: true }), packMesh({ name: 'hat', kind: 'sticker', piece: sticker.patch, aspect: sticker.aspect })];
});
for (const item of worn('itself')) put('base', () => [all(item, item)]);
for (const item of worn('side')) for (const side of [-1, 1]) put('base', () => [all(`${item}/${side}`, `${item}/${side}`)]);

for (const { id } of shapes) if (id !== 'suave') put(`shape-${id}`, () => [packShape('apart', source.shape(`formato/${id}`).apart)]);
for (const [field, from, list] of [['eyes', 'olhos', eyes], ['brows', 'sobrancelhas', brows], ['mouth', 'boca', mouths]]) {
  for (const { id } of list) put(`${field}-${id}`, () => [all(field, `${from}/${id}`)]);
}
for (const { id } of noses) put(`nose-${id}`, () => [all('nose', `nariz/${id}`), ...worn('nose').map(piercing => all(piercing, `${piercing}/${id}`))]);
for (const { id } of ears) put(`ears-${id}`, () => [...[-1, 1].map(side => all(`${side}`, `orelhas/${id}/${side}`))]);
for (const { id } of marks) put('marks', () => [all(id, `marcas/${id}`)]);
for (const [field, from, list] of [['hair', 'cabelo', hairs], ['beard', 'barba', beards]]) {
  for (const { id } of list) put(`${field}-${id}`, () => [all(field, `${from}/${id}`), mask(field, `${from}/${id}/pele`), source.has(`${from}/${id}`) ? cast(field, read(`${from}/${id}`), field === 'hair' ? 0.16 : 0.07) : []]);
}
for (const id of worn('temples')) put(`glasses-${id}`, () => [all('front', `oculos-${id}`), ...[-1, 1].map(side => all(`${side}`, `oculos-${id}/${side}`))]);
for (const item of worn('hair')) for (const { id } of hairs) put(`extras-${id}`, () => [all(item, `${item}/${id}`)]);

/** where the logo goes on each of the clothes: small on the chest, large on the back; `up` and `across` are of its middle */
const front = (across, up, wide, tall) => ({ middle: [across, up, 0], towards: [0, 0, -1], wide, tall }), back = (up, wide, tall) => ({ middle: [0, up, 0], towards: [0, 0, 1], wide, tall });
const printed = {
  escritorio: [front(-0.2, 0.945, 0.15, 0.13), back(0.98, 0.32, 0.22)], fabrica: [front(-0.119, 1.065, 0.17, 0.125), back(1.065, 0.236, 0.18)],
  treino: [front(0.145, 0.98, 0.22, 0.145), back(0.97, 0.38, 0.27)], moletom: [front(0.185, 0.965, 0.18, 0.13), back(0.74, 0.36, 0.22)],
  macacao: [front(0, 0.838, 0.22, 0.13), back(0.76, 0.32, 0.2)], vestido: [front(0.145, 0.985, 0.18, 0.125), back(0.97, 0.32, 0.23)],
  jaleco: [front(-0.175, 0.86, 0.18, 0.13), back(0.95, 0.38, 0.27)], blazer: [front(-0.2, 0.95, 0.14, 0.11), back(0.97, 0.38, 0.27)],
};
/** what the source has drawn there */
const drawnLogo = new Set(['#3880C3', '#FCB315', '#ED1F24', '#7BC142'].map(name => source.paints.indexOf(name)));
const badged = ['escritorio', 'fabrica', 'jaleco'], shortSleeved = ['treino', 'macacao', 'vestido'];
/** what is sewn where the logo goes, and leaves its place to it: the pocket of the overalls */
const underLogo = (outfit, piece) => {
  if (outfit !== 'macacao') return piece;
  const [{ middle: [across, up], wide, tall }] = printed[outfit];
  const gone = new Set(bodiesOf(piece).filter(body => body.length < 400 && body.flat().every(vertex => { const [x, y, z] = piece.position.subarray(vertex * 3, vertex * 3 + 3); return z > 0 && Math.abs(x - across) < wide * 0.62 && Math.abs(y - up) < tall * 0.62; })).flat(2));
  return without(piece, ([corner]) => gone.has(corner));
};
/** the highest lace of a boot is inside the trousers, and only came out of their hem in pieces */
const laced = piece => {
  const lace = source.paints.indexOf('#d9a03c'), high = new Set(bodiesOf(piece).filter(body => body.flat().every(vertex => piece.paint[vertex * 4] === lace && piece.position[vertex * 3 + 1] > 0.17 && piece.position[vertex * 3 + 1] < 0.24)).flat(2));
  return high.size ? without(piece, ([corner]) => high.has(corner)) : piece;
};
function dressed(outfit) {
  let piece = laced(source.piece(`corpo/${outfit}`)), badge = null;
  const clean = () => { const card = source.paints.indexOf('cracha'), { paint } = piece; return cleanBadge(piece, vertex => paint[vertex * 4] === card); };
  const { paint } = piece;
  piece = badged.includes(outfit) ? clean().piece : without(piece, corners => corners.every(corner => drawnLogo.has(paint[corner * 4])));
  const iron = cloth => ironedClothes(cloth, { skin: source.paints.indexOf('pele'), stripe: source.paints.indexOf('refletivo') });
  if (outfit === 'macacao') {
    const colours = ['colete', 'camisa'].map(name => source.paints.indexOf(name)), { plain, shirt } = withoutStripes(underLogo(outfit, piece), colours);
    piece = striped(iron(plain), shirt, colours);
  } else piece = iron(piece);
  if (badged.includes(outfit)) badge = clean();
  const clothes = repaint(piece, numbers, outfit), body = shaded(clothes, { beside: [skin], reach: 0.32, kept: 0.7 });
  const logos = printed[outfit].map(place => dropPatch(clothes, place));
  const own = [];
  if (shortSleeved.includes(outfit)) {
    const shade = castOn(bareArms, clothes, { reach: 0.13 });
    own.push({ ...bareArms, tint: bareArms.tint.map((value, at) => (at % 4 === 2 ? shade[at >> 2] : value)) });
  }
  return [
    packMesh({ name: 'outfit', kind: 'solid', piece: joined(body, own) }), badge ? packMesh({ name: 'outfit', kind: 'card', piece: badge.patch, aspect: badge.aspect }) : [],
    logos.map(({ patch, aspect }) => packMesh({ name: 'outfit', kind: 'sticker', piece: patch, aspect })),
    // the arms are darker where they come out of the sleeves
    packMask('hands', castOn(hands, clothes, { reach: 0.13 }), handsOrder, 'shade'),
  ].flat();
}
for (const { id } of outfits) put(`outfit-${id}`, () => dressed(id));

/** The bytes of a file; nothing when there is nothing to put in it: a choice may be to have no beard, or no hair. */
function bytesOf(name) {
  const pieces = files.get(name).flatMap(make => make()).flat();
  return pieces.length ? packFile(pieces) : null;
}

if (isMainThread) {
  const wanted = [...files.keys()].filter(name => !only.length || only.includes(name)), done = new Map();
  // each worker takes the next file when it is through with one: the whole library is a few seconds instead of a minute
  await Promise.all(Array.from({ length: Math.min(wanted.length, 6, availableParallelism()) }, () => new Promise((finish, fail) => {
    const worker = new Worker(new URL(import.meta.url), { workerData: { said: [folder] } });
    const next = () => { const name = wanted.shift(); if (name) worker.postMessage(name); else { worker.postMessage(null); finish(); } };
    worker.on('message', ([name, bytes]) => { if (bytes) done.set(name, bytes); next(); });
    worker.on('error', fail);
    next();
  })));
  mkdirSync(library, { recursive: true });
  if (!only.length) for (const old of readdirSync(library)) if (old.endsWith('.buddy')) rmSync(join(library, old));
  let total = 0;
  for (const [name, bytes] of done) {
    total += bytes.length;
    writeFileSync(join(library, `${name}.buddy`), bytes);
  }
  console.log(`${done.size} files, ${(total / 1024 / 1024).toFixed(1)} MB before they are squeezed`);
} else parentPort.on('message', name => { if (name === null) parentPort.close(); else parentPort.postMessage([name, bytesOf(name)]); });
