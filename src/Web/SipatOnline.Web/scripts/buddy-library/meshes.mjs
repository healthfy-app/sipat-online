/** The meshes of a whole file, packed tighter than Blender exports them. */
import { createHash } from 'node:crypto';
import { BYTE, floats, FLOAT, INDICES, UBYTE, USHORT, values, VERTICES } from './glb.mjs';

/** The bones, with the meshes named, go to the part; the other meshes of the whole file stay out. */
export function copyNodes(source, part, meshNodes, name) {
  const kept = source.json.nodes.map((node, index) => node.mesh === undefined || meshNodes.includes(index));
  const moved = new Map();
  kept.forEach((stays, index) => { if (stays) moved.set(index, moved.size); });
  part.json.nodes = source.json.nodes.flatMap((node, index) => {
    if (!kept[index]) return [];
    const { children, mesh: _mesh, skin: _skin, ...rest } = node;
    const still = children?.filter(child => kept[child]).map(child => moved.get(child));
    return [still?.length ? { ...rest, children: still } : rest];
  });
  part.json.scenes = [{ name, nodes: source.json.scenes[source.json.scene ?? 0].nodes.filter(node => moved.has(node)).map(node => moved.get(node)) }];
  return moved;
}

/** Everything a mesh is made of, as it is in the whole file: two files share a part when this is the same. */
export function meshPrint(source, node) {
  const hash = createHash('sha1');
  for (const primitive of source.json.meshes[node.mesh].primitives) {
    for (const [name, index] of [...Object.entries(primitive.attributes).sort(), ['indices', primitive.indices]]) {
      hash.update(name).update(Buffer.from(values(source, index).buffer));
    }
    hash.update(JSON.stringify(source.json.materials[primitive.material].pbrMetallicRoughness.baseColorFactor ?? 'palette'));
  }
  return hash.digest('hex');
}

/** the bones that carry skin in some part, and every texture coordinate written: gathered as the parts are packed */
export const deform = new Set();
export const texcoords = [];

/** The corners of a mesh and the triangles between them, packed into the part: what comes back is its primitive, without a material. */
export function pack(source, part, { position, normal, uv, joint, weight, index }) {
  const count = position.length / 3;
  const attributes = {};

  // positions stay as they are: they are what the skeleton was bound against
  const low = [Infinity, Infinity, Infinity], high = [-Infinity, -Infinity, -Infinity];
  for (let item = 0; item < position.length; item += 1) {
    const value = Math.fround(position[item]);
    low[item % 3] = Math.min(low[item % 3], value);
    high[item % 3] = Math.max(high[item % 3], value);
  }
  attributes.POSITION = part.accessor(floats(position), FLOAT, 'VEC3', count, { min: low, max: high }, { target: VERTICES });

  // a normal in three bytes, on a boundary of four
  const normals = Buffer.alloc(count * 4);
  for (let item = 0; item < count; item += 1) {
    const size = Math.hypot(normal[item * 3], normal[item * 3 + 1], normal[item * 3 + 2]) || 1;
    for (let axis = 0; axis < 3; axis += 1) normals.writeInt8(Math.max(-127, Math.min(127, Math.round((normal[item * 3 + axis] / size) * 127))), item * 4 + axis);
  }
  attributes.NORMAL = part.accessor(normals, BYTE, 'VEC3', count, { normalized: true }, { target: VERTICES, byteStride: 4 });

  // where on its picture each corner falls: sixteen bits are finer than any texel of it
  if (uv.some(value => value < 0 || value > 1)) throw new Error('a texture coordinate outside the picture');
  const uvs = Buffer.alloc(count * 4);
  uv.forEach((value, at) => uvs.writeUInt16LE(Math.round(value * 65535), at * 2));
  attributes.TEXCOORD_0 = part.accessor(uvs, USHORT, 'VEC2', count, { normalized: true }, { target: VERTICES });

  // the bones of each corner and how much each one pulls: in bytes that add up to exactly one
  const joints = Buffer.alloc(count * 4), weights = Buffer.alloc(count * 4);
  for (let item = 0; item < count; item += 1) {
    const pulls = [0, 1, 2, 3].map(slot => Math.max(0, weight[item * 4 + slot]));
    const total = pulls.reduce((sum, value) => sum + value, 0) || 1;
    const exact = pulls.map(value => (value / total) * 255);
    const whole = exact.map(Math.floor);
    let left = 255 - whole.reduce((sum, value) => sum + value, 0);
    [0, 1, 2, 3].sort((a, b) => (exact[b] - whole[b]) - (exact[a] - whole[a])).forEach(slot => { if (left > 0) { whole[slot] += 1; left -= 1; } });
    for (let slot = 0; slot < 4; slot += 1) {
      const bone = whole[slot] ? joint[item * 4 + slot] : 0;
      if (bone > 255) throw new Error('more bones than a byte holds');
      joints.writeUInt8(bone, item * 4 + slot);
      weights.writeUInt8(whole[slot], item * 4 + slot);
      if (whole[slot]) deform.add(source.json.nodes[source.json.skins[0].joints[bone]].name);
    }
  }
  attributes.JOINTS_0 = part.accessor(joints, UBYTE, 'VEC4', count, {}, { target: VERTICES });
  attributes.WEIGHTS_0 = part.accessor(weights, UBYTE, 'VEC4', count, { normalized: true }, { target: VERTICES });

  if (count > 65535) throw new Error('more corners than a short counts');
  const indices = Buffer.alloc(index.length * 2);
  index.forEach((value, at) => indices.writeUInt16LE(value, at * 2));
  return { attributes, indices: part.accessor(indices, USHORT, 'SCALAR', index.length, {}, { target: INDICES }) };
}

/** A mesh of the whole file, as it is, or with its corners moved by `reshape`. */
export function encodePrimitive(source, primitive, part, materials, reshape) {
  const { POSITION, NORMAL, TEXCOORD_0, JOINTS_0, WEIGHTS_0, ...others } = primitive.attributes;
  if (Object.keys(others).length || (primitive.mode ?? 4) !== 4) throw new Error(`a mesh this script does not know: ${JSON.stringify(primitive)}`);
  const position = values(source, POSITION), uv = values(source, TEXCOORD_0);
  reshape?.(position);
  texcoords.push(uv);
  const packed = pack(source, part, { position, normal: values(source, NORMAL), uv, joint: values(source, JOINTS_0), weight: values(source, WEIGHTS_0), index: values(source, primitive.indices) });

  if (!materials.has(primitive.material)) {
    // the palette is handed to the material when the character is put together: the file carries no picture
    const { pbrMetallicRoughness: { baseColorTexture: _texture, ...surface }, ...material } = source.json.materials[primitive.material];
    part.json.materials.push({ ...material, pbrMetallicRoughness: surface });
    materials.set(primitive.material, part.json.materials.length - 1);
  }
  return { ...packed, material: materials.get(primitive.material) };
}
