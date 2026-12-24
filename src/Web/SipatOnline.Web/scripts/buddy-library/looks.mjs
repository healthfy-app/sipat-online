/** The whole files exported from Blender, one for each look, and what they have to share to become parts. */
import { readdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { readGlb, sha, values } from './glb.mjs';
import { meshPrint } from './meshes.mjs';
import { decodePng, embeddedPicture, shrink } from './palette.mjs';

export const sourceDir = join(dirname(fileURLToPath(import.meta.url)), '..', 'buddy-source');
/** the palette leaves Blender at 1024 px; its cells are flat gradients, and a quarter of that shows the same */
export const paletteSize = 256;

export const looks = readdirSync(sourceDir).filter(name => name.endsWith('.glb')).sort().map(name => {
  const found = /^(homem|mulher|sem-genero)-(fabrica|escritorio)-(.+)\.glb$/.exec(name);
  if (!found) throw new Error(`${name}: a look is named <kind>-<uniform>-<tone>.glb`);
  return { name, kind: found[1], outfit: found[2], tone: found[3], glb: readGlb(join(sourceDir, name)) };
});
if (!looks.length) throw new Error(`no whole files in ${sourceDir}`);
const unique = list => [...new Set(list)];
export const kinds = unique(looks.map(look => look.kind)), outfits = unique(looks.map(look => look.outfit)), tones = unique(looks.map(look => look.tone));

// what every part is hung on has to be one and the same: the bones, how they are bound, and the animations
const rigPrint = look => {
  const { json } = look.glb;
  const skin = json.skins[0];
  const bones = skin.joints.map(bone => { const { children, ...node } = json.nodes[bone]; return { ...node, children: children?.map(child => json.nodes[child].name) }; });
  const clips = json.animations.map(clip => [clip.name, clip.channels.map(channel => {
    const sampler = clip.samplers[channel.sampler];
    return [json.nodes[channel.target.node].name, channel.target.path, sampler.interpolation, sha(Buffer.from(values(look.glb, sampler.input).buffer)), sha(Buffer.from(values(look.glb, sampler.output).buffer))];
  })]);
  return sha(JSON.stringify([bones, clips]) + sha(Buffer.from(values(look.glb, skin.inverseBindMatrices).buffer)));
};
const rig = rigPrint(looks[0]);
for (const look of looks) if (rigPrint(look) !== rig) throw new Error(`${look.name}: its skeleton or its animations are not the ones of ${looks[0].name}`);

export const isHat = name => name.startsWith('Hard Hat');
export const isHead = name => name.endsWith('_Head');
export const meshNames = (look, wanted) => look.glb.json.nodes.filter(node => node.mesh !== undefined && wanted(node.name)).map(node => node.name);
/** The same meshes in every one of these whole files, or it is not one part. */
export function shared(group, wanted, what) {
  const print = look => JSON.stringify(look.glb.json.nodes.filter(node => node.mesh !== undefined && wanted(node.name)).map(node => [node.name, meshPrint(look.glb, node)]));
  for (const look of group) if (print(look) !== print(group[0])) throw new Error(`${what}: ${look.name} is not like ${group[0].name}`);
  return group[0];
}

// the colours: one palette for each uniform and tone, whatever the kind
export const palettes = [];
for (const outfit of outfits) for (const tone of tones) {
  const group = looks.filter(look => look.outfit === outfit && look.tone === tone);
  const picture = embeddedPicture(group[0].glb);
  for (const look of group) if (sha(embeddedPicture(look.glb)) !== sha(picture)) throw new Error(`paleta-${outfit}-${tone}: ${look.name} is not painted like ${group[0].name}`);
  palettes.push({ outfit, tone, picture, small: shrink(decodePng(picture), paletteSize) });
}
