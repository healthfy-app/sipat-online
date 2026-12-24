/**
 * Builds the light library of characters (src/learning/buddy/library) from the whole files exported from Blender
 * (scripts/buddy-source, one for each look).
 *
 * Every whole file repeats the same things: the ten animations, the body of its uniform, the head of its kind, a
 * palette. Here each of them is written once, as a part, and a character is put together from its parts when it is
 * shown (see catalog.ts and buddyScene.ts):
 *
 *   movimentos.glb                 the skeleton and the animations, the same for everyone
 *   roupa-<uniform>.glb            arms, body and legs in that uniform, with what hangs on it (tie, badge)
 *   cabeca-<kind>.glb              the head, hair included
 *   capacete-<kind>.glb            the hard hat, fitted to that head
 *   paleta-<uniform>-<tone>.png    the colours: the meshes only say which cell of it each face takes
 *
 * A head made after the library does not come as thirty whole files: it comes alone, in scripts/buddy-source/cabecas,
 * skinned to the same skeleton, and goes with every uniform and every tone there is (see
 * below, for what its files are and what is asked of them). It becomes cabeca-<id>.glb and capacete-<id>.glb.
 *
 * Two things are added that Blender did not make: on the front of each hard hat and on the card of the badge, a patch
 * that says where the logo of the person's company goes. The logo itself, like the company's colour on the uniform, is
 * of no file: the screen puts them on when it draws the character (src/learning/buddy/brand.ts).
 *
 * The parts are also packed tighter than Blender exports them: normals in bytes, texture coordinates and animated
 * rotations in shorts, weights in bytes, and no animation channel that only repeats the pose a bone rests in or moves
 * a bone that carries no skin.
 *
 * No dependencies: `node scripts/build-buddy-library.mjs`. It stops if two files that should share a part differ.
 */
import { mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { gzipSync } from 'node:zlib';
import { headPrint, heads } from './buddy-library/heads.mjs';
import { badgeFace, hatSticker } from './buddy-library/logoPatches.mjs';
import { isHat, isHead, kinds, looks, meshNames, outfits, palettes, paletteSize, shared, sourceDir } from './buddy-library/looks.mjs';
import { texcoords } from './buddy-library/meshes.mjs';
import { decodePng, encodePng, sample } from './buddy-library/palette.mjs';
import { meshPart, movesPart, outDir } from './buddy-library/parts.mjs';

/** The hard hat of a file, with the sticker for the logo on its front. */
function hatPart(look, file) {
  const sticker = hatSticker(look.glb);
  return meshPart(look, meshNames(look, isHat), file, {
    // the ridge is pressed flat against where it now ends: what was in front of that stays inside the dome
    reshape: (name, position) => { if (name === 'Hard Hat Ridge') for (let at = 2; at < position.length; at += 3) position[at] = Math.min(position[at], sticker.behind); },
    patches: [sticker.patch],
  });
}

rmSync(outDir, { recursive: true, force: true });
mkdirSync(outDir, { recursive: true });
const written = [];
for (const outfit of outfits) {
  const from = shared(looks.filter(look => look.outfit === outfit), name => !isHat(name) && !isHead(name), `roupa-${outfit}`);
  const names = meshNames(from, name => !isHat(name) && !isHead(name));
  written.push(meshPart(from, names, `roupa-${outfit}.glb`, { patches: names.includes('Badge') ? [badgeFace(from.glb)] : [] }));
}
for (const kind of kinds) {
  const head = shared(looks.filter(look => look.kind === kind), isHead, `cabeca-${kind}`);
  written.push(meshPart(head, meshNames(head, isHead), `cabeca-${kind}.glb`));
  const wearing = looks.filter(look => look.kind === kind && meshNames(look, isHat).length);
  if (wearing.length) written.push(hatPart(shared(wearing, isHat, `capacete-${kind}`), `capacete-${kind}.glb`));
}
for (const [id, { worn, loose }] of heads) {
  const bare = loose ?? worn;
  written.push(meshPart(bare, meshNames(bare, isHead), `cabeca-${id}.glb`));
  // under the hard hat the head is a part of its own only when it is another mesh
  if (loose && headPrint(loose) !== headPrint(worn)) written.push(meshPart(worn, meshNames(worn, isHead), `cabeca-${id}-capacete.glb`));
  written.push(hatPart(worn, `capacete-${id}.glb`));
}
const moves = movesPart(looks[0], 'movimentos.glb');
written.push(moves);

let worst = 0;
for (const { outfit, tone, picture, small } of palettes) {
  const whole = decodePng(picture);
  // at every corner of every mesh, the colour the small palette gives against the one the whole palette gave
  for (const uv of texcoords) for (let item = 0; item < uv.length; item += 2) for (let channel = 0; channel < 3; channel += 1) {
    worst = Math.max(worst, Math.abs(sample(whole, uv[item], uv[item + 1], channel) - sample(small, uv[item], uv[item + 1], channel)));
  }
  const file = `paleta-${outfit}-${tone}.png`;
  const bytes = encodePng(small);
  writeFileSync(join(outDir, file), bytes);
  written.push({ file, bytes });
}

const kb = bytes => `${(bytes / 1024).toFixed(1).padStart(7)} KB`;
const before = looks.reduce((sum, look) => sum + readFileSync(join(sourceDir, look.name)).length, 0);
let total = 0, squeezed = 0;
for (const { file, bytes } of written) {
  const gz = gzipSync(bytes, { level: 5 }).length;
  total += bytes.length;
  squeezed += file.endsWith('.png') ? bytes.length : gz;
  console.log(`${file.padEnd(34)} ${kb(bytes.length)}   gzip ${kb(file.endsWith('.png') ? bytes.length : gz)}`);
}
console.log(`\n${looks.length} whole files, ${kb(before)}${heads.size ? ` and ${heads.size} ${heads.size > 1 ? 'heads' : 'head'} that came alone` : ''}  ->  ${written.length} parts, ${kb(total)} (${kb(squeezed)} as the server sends them)`);
for (const { file, bytes } of written) {
  if ([...heads.keys()].some(id => file.startsWith(`cabeca-${id}`)) && bytes.length > 80 * 1024) console.log(`${file}: heavier than the 80 KB a head is asked to stay under`);
}
console.log(`animation channels: ${moves.dropped.kept} kept, ${moves.dropped.idle} of bones that carry no skin and ${moves.dropped.still} that only repeat the resting pose left out`);
console.log(`palette at ${paletteSize} px: at most ${worst.toFixed(2)} of 255 away from the whole one at a corner of a mesh`);
