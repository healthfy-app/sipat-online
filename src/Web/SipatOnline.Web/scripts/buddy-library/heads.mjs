/**
 * The heads that come alone.
 *
 * A head made after the library comes in scripts/buddy-source/cabecas, skinned to the skeleton of the library:
 *
 *   <id>-capacete.glb   the head as it is under the hard hat, and the hard hat fitted to it (Hard Hat, Hard Hat Ridge)
 *   <id>.glb            the head without the hard hat, only when it is another mesh (hair the hat would press down)
 *
 * Such a file needs no body and no animations: the skeleton and the meshes named are all that is read of it. What a
 * head has to be to fit is checked before anything is written, and a mistake stops the build saying which file and
 * why, instead of showing up later as a character with its hair on its shoulder.
 */
import { createHash } from 'node:crypto';
import { existsSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { readGlb, values } from './glb.mjs';
import { isHat, isHead, kinds, looks, meshNames, palettes, paletteSize, sourceDir, tones } from './looks.mjs';
import { meshPrint } from './meshes.mjs';

const headsDir = join(sourceDir, 'cabecas');
const rigBones = looks[0].glb.json.skins[0].joints.map(bone => looks[0].glb.json.nodes[bone].name);
const rigBound = values(looks[0].glb, looks[0].glb.json.skins[0].inverseBindMatrices);
const bodyNames = new Set(looks.flatMap(look => meshNames(look, name => !isHat(name) && !isHead(name))));
const hatPaints = new Set(looks.flatMap(look => look.glb.json.nodes.filter(node => node.mesh !== undefined && isHat(node.name))
  .flatMap(node => look.glb.json.meshes[node.mesh].primitives.map(primitive => look.glb.json.materials[primitive.material].name))));
/** the cells of the palette (column, row) that take the company's colours: paintOf, in src/learning/buddy/catalog.ts */
const companyCells = ['0,1', '1,3', '2,3'];
const cellPrint = (image, column, row) => {
  const wide = image.wide / 8, tall = image.tall / 4, hash = createHash('sha1');
  for (let y = row * tall; y < (row + 1) * tall; y += 1) hash.update(image.rgb.subarray((y * image.wide + column * wide) * 3, (y * image.wide + (column + 1) * wide) * 3));
  return hash.digest('hex');
};

function checkHead(look, withHat) {
  const fail = why => { throw new Error(`cabecas/${look.name}: ${why}`); };
  const { json } = look.glb;

  // hung on the skeleton of the body: the same bones, in the same order, bound in the same place
  const skin = json.skins?.[0];
  if (!skin) fail('it has no skeleton: a head comes skinned to the rig of the library');
  const bones = skin.joints.map(bone => json.nodes[bone].name);
  const off = rigBones.findIndex((name, at) => name !== bones[at]);
  if (off >= 0) fail(`bone ${off} of its skeleton is "${bones[off] ?? 'missing'}" and in the library it is "${rigBones[off]}": the bones have to be the same, in the same order`);
  if (bones.length !== rigBones.length) fail(`its skeleton has ${bones.length} bones and the one of the library has ${rigBones.length}`);
  const bound = values(look.glb, skin.inverseBindMatrices);
  let far = 0, where = 0;
  for (let at = 0; at < rigBound.length; at += 1) { const gap = Math.abs(bound[at] - rigBound[at]); if (!(gap <= far)) { far = gap; where = at; } }
  if (!(far <= 1e-4)) fail(`bone "${bones[Math.floor(where / 16)]}" is not bound where the library binds it (off by ${far.toFixed(5)}): the rig was moved, turned or scaled before the export`);

  // every mesh is known: what is neither head, hard hat nor body would be left out without a word
  const meshes = json.nodes.filter(node => node.mesh !== undefined);
  if (!meshes.some(node => isHead(node.name))) fail('none of its meshes is named ..._Head: that is how the head is told from the rest');
  for (const node of meshes) {
    if (isHead(node.name) || bodyNames.has(node.name)) continue;
    if (!isHat(node.name)) fail(`mesh "${node.name}" is not the head (..._Head), nor the hard hat, nor a part of the body: it would be left out of the character`);
    if (!withHat) fail(`mesh "${node.name}": the hard hat goes in the file named <id>-capacete.glb`);
  }
  if (withHat) for (const name of ['Hard Hat', 'Hard Hat Ridge']) {
    const hat = meshes.filter(node => node.name === name);
    if (hat.length !== 1) fail(`it has ${hat.length} meshes named "${name}": a hard hat is one "Hard Hat" and one "Hard Hat Ridge"`);
    for (const primitive of json.meshes[hat[0].mesh].primitives) {
      const paint = json.materials?.[primitive.material]?.name;
      if (!hatPaints.has(paint)) fail(`"${name}" is painted with "${paint}", which is not a material of the hard hats of the library (${[...hatPaints].join(', ')})`);
    }
  }

  // painted from the palette alone, each face from one cell, away from the edges of the cell
  const cellWide = paletteSize / 8, cellTall = paletteSize / 4;
  const used = new Set();
  for (const node of meshes.filter(item => isHead(item.name))) for (const primitive of json.meshes[node.mesh].primitives) {
    const paint = json.materials?.[primitive.material]?.name;
    if (paint !== 'SIPAT Palette') fail(`${node.name} is painted with "${paint}": a head takes all its colours from the palette, with the material "SIPAT Palette"`);
    if (primitive.attributes.TEXCOORD_0 === undefined) fail(`${node.name} has no texture coordinates`);
    const uv = values(look.glb, primitive.attributes.TEXCOORD_0), index = values(look.glb, primitive.indices);
    const cellOf = corner => `${Math.floor(uv[corner * 2] * 8)},${Math.floor(uv[corner * 2 + 1] * 4)}`;
    for (let corner = 0; corner < uv.length / 2; corner += 1) {
      const u = uv[corner * 2], v = uv[corner * 2 + 1];
      if (!(u >= 0 && u <= 1 && v >= 0 && v <= 1)) fail(`${node.name} has a texture coordinate outside the palette`);
      const across = ((u * 8) % 1) * cellWide, down = ((v * 4) % 1) * cellTall;
      const near = Math.min(across, cellWide - across, down, cellTall - down);
      if (near < 1) fail(`${node.name} has a corner ${near.toFixed(2)} of a point from the edge of cell (${cellOf(corner)}), on the ${paletteSize} points of the palette: under 1, the colour of the cell beside it shows there`);
      used.add(cellOf(corner));
    }
    for (let at = 0; at < index.length; at += 3) {
      const [first, second, third] = [0, 1, 2].map(k => cellOf(index[at + k]));
      if (first !== second || first !== third) fail(`${node.name} has a face that goes from cell (${first}) of the palette to cell (${first !== second ? second : third}): each face takes its colour from one cell`);
    }
  }

  // a head goes with every uniform and every company: its cells are the same in all of them
  for (const name of used) {
    if (companyCells.includes(name)) fail(`it is painted from cell (${name}) of the palette, which takes the company's colour: it would change with the company`);
    const [column, row] = name.split(',').map(Number);
    for (const tone of tones) {
      const prints = palettes.filter(palette => palette.tone === tone).map(palette => cellPrint(palette.small, column, row));
      if (new Set(prints).size > 1) fail(`it is painted from cell (${name}) of the palette, which is not the same in every uniform (tone ${tone}): a head goes with all of them`);
    }
  }
}

export const heads = new Map();
if (existsSync(headsDir)) for (const name of readdirSync(headsDir).filter(item => item.endsWith('.glb')).sort()) {
  const found = /^([a-z0-9]+(?:-[a-z0-9]+)*?)(-capacete)?\.glb$/.exec(name);
  if (!found) throw new Error(`cabecas/${name}: a head is named <id>.glb or <id>-capacete.glb, in small letters, digits and hyphens`);
  const [, id, worn] = found;
  if (kinds.includes(id)) throw new Error(`cabecas/${name}: "${id}" is already a kind of the whole files`);
  heads.set(id, { ...heads.get(id), [worn ? 'worn' : 'loose']: { name, glb: readGlb(join(headsDir, name)) } });
}
for (const [id, { worn, loose }] of heads) {
  if (!worn) throw new Error(`cabecas/${id}.glb: ${id}-capacete.glb is not beside it: with the factory uniform a head needs its hard hat`);
  checkHead(worn, true);
  if (loose) checkHead(loose, false);
}
export const headPrint = look => JSON.stringify(look.glb.json.nodes.filter(node => node.mesh !== undefined && isHead(node.name)).map(node => [node.name, meshPrint(look.glb, node)]));
