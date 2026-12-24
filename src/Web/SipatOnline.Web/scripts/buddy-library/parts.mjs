/** The parts a character is put together from, written in the folder of the library. */
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { FLOAT, floats, Part, sha, SHORT, values } from './glb.mjs';
import { copyNodes, deform, encodePrimitive, pack } from './meshes.mjs';

export const outDir = join(dirname(fileURLToPath(import.meta.url)), '..', '..', 'src', 'learning', 'buddy', 'library');

/** A part with meshes: the skeleton they hang on, the meshes named and, on top of them, the patches for the logo. */
export function meshPart(look, names, file, { reshape, patches = [] } = {}) {
  const source = look.glb;
  const part = new Part();
  const meshNodes = source.json.nodes.flatMap((node, index) => (node.mesh !== undefined && names.includes(node.name) ? [index] : []));
  if (meshNodes.length !== names.length) throw new Error(`${look.name}: expected ${names.join(', ')}`);
  const moved = copyNodes(source, part, meshNodes, file);
  const skin = source.json.skins[0];
  part.json.extensionsUsed = ['KHR_mesh_quantization'];
  part.json.extensionsRequired = ['KHR_mesh_quantization'];
  part.json.materials = [];
  part.json.meshes = [];
  part.json.skins = [{
    name: skin.name,
    joints: skin.joints.map(bone => moved.get(bone)),
    inverseBindMatrices: part.accessor(floats(values(source, skin.inverseBindMatrices)), FLOAT, 'MAT4', skin.joints.length),
  }];
  const materials = new Map();
  for (const index of meshNodes) {
    const node = part.json.nodes[moved.get(index)];
    node.mesh = part.json.meshes.length;
    node.skin = 0;
    part.json.meshes.push({
      name: node.name,
      primitives: source.json.meshes[source.json.nodes[index].mesh].primitives.map(primitive => encodePrimitive(source, primitive, part, materials, reshape && (position => reshape(node.name, position)))),
    });
  }
  for (const { name, extras, ...corners } of patches) {
    // nothing shows where the logo's picture is clear, and the patch is lit as what is under it
    part.json.materials.push({ name: 'SIPAT Logo', pbrMetallicRoughness: { metallicFactor: 0, roughnessFactor: 0.6 }, alphaMode: 'BLEND' });
    part.json.meshes.push({ name, primitives: [{ ...pack(source, part, corners), material: part.json.materials.length - 1 }] });
    part.json.nodes.push({ name, mesh: part.json.meshes.length - 1, skin: 0, extras });
    part.json.scenes[0].nodes.push(part.json.nodes.length - 1);
  }
  return { file, bytes: part.write(join(outDir, file)) };
}

/** The skeleton and the animations, without what would change nothing on the screen. */
export function movesPart(look, file) {
  const source = look.glb;
  const part = new Part();
  const moved = copyNodes(source, part, [], file);
  // a bone matters when it carries skin, or when one that does hangs from it
  const parentOf = new Map();
  source.json.nodes.forEach((node, index) => node.children?.forEach(child => parentOf.set(child, index)));
  const named = new Map(source.json.nodes.map((node, index) => [node.name, index]));
  const matters = new Set();
  for (const bone of deform) for (let up = named.get(bone); up !== undefined && !matters.has(up); up = parentOf.get(up)) matters.add(up);

  const rest = { translation: [0, 0, 0], rotation: [0, 0, 0, 1], scale: [1, 1, 1] };
  const slack = { translation: 1e-5, rotation: 1e-4, scale: 1e-4 };
  const times = new Map();
  const dropped = { idle: 0, still: 0, kept: 0 };
  part.json.animations = source.json.animations.map(clip => {
    const samplers = [], channels = [];
    for (const channel of clip.channels) {
      const { node, path } = channel.target;
      const sampler = clip.samplers[channel.sampler];
      if ((sampler.interpolation ?? 'LINEAR') === 'CUBICSPLINE') throw new Error('an animation in curves: this script only knows straight ones');
      if (!matters.has(node)) { dropped.idle += 1; continue; }
      const output = values(source, sampler.output);
      const size = path === 'rotation' ? 4 : 3;
      const pose = source.json.nodes[node][path] ?? rest[path];
      // the same pose the bone rests in, on every key: the bone is already there (a rotation is the same with every sign turned)
      const same = sign => output.every((value, index) => Math.abs(value - sign * pose[index % size]) <= slack[path]);
      if (same(1) || (path === 'rotation' && same(-1))) { dropped.still += 1; continue; }
      dropped.kept += 1;

      const input = source.json.accessors[sampler.input];
      const moments = floats(values(source, sampler.input));
      const key = sha(moments);
      if (!times.has(key)) times.set(key, part.accessor(moments, FLOAT, 'SCALAR', input.count, { min: input.min, max: input.max }));
      let out;
      if (path === 'rotation') {
        const turns = Buffer.alloc(output.length * 2);
        output.forEach((value, index) => turns.writeInt16LE(Math.max(-32767, Math.min(32767, Math.round(value * 32767))), index * 2));
        out = part.accessor(turns, SHORT, 'VEC4', output.length / 4, { normalized: true });
      } else {
        out = part.accessor(floats(output), FLOAT, 'VEC3', output.length / 3);
      }
      samplers.push({ input: times.get(key), interpolation: sampler.interpolation ?? 'LINEAR', output: out });
      channels.push({ sampler: samplers.length - 1, target: { node: moved.get(node), path } });
    }
    return { name: clip.name, channels, samplers };
  });
  return { file, bytes: part.write(join(outDir, file)), dropped };
}
