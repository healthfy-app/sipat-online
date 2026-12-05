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
 * skinned to the same skeleton, and goes with every uniform and every tone there is (see "the heads that come alone",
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
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { deflateSync, gzipSync, inflateSync } from 'node:zlib';

const here = dirname(fileURLToPath(import.meta.url));
const sourceDir = join(here, 'buddy-source');
const outDir = join(here, '..', 'src', 'learning', 'buddy', 'library');
/** the palette leaves Blender at 1024 px; its cells are flat gradients, and a quarter of that shows the same */
const paletteSize = 256;

const BYTE = 5120, UBYTE = 5121, SHORT = 5122, USHORT = 5123, UINT = 5125, FLOAT = 5126;
const width = { [BYTE]: 1, [UBYTE]: 1, [SHORT]: 2, [USHORT]: 2, [UINT]: 4, [FLOAT]: 4 };
const arity = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4, MAT4: 16 };
const VERTICES = 34962, INDICES = 34963;
const sha = bytes => createHash('sha1').update(bytes).digest('hex');

function readGlb(file) {
  const data = readFileSync(file);
  if (data.readUInt32LE(0) !== 0x46546c67) throw new Error(`${file}: not a GLB`);
  let at = 12, json = null, bin = null;
  while (at < data.length) {
    const length = data.readUInt32LE(at), kind = data.readUInt32LE(at + 4);
    const body = data.subarray(at + 8, at + 8 + length);
    if (kind === 0x4e4f534a) json = JSON.parse(body.toString('utf8'));
    else if (kind === 0x004e4942) bin = body;
    at += 8 + length;
  }
  return { json, bin };
}

/** The values of an accessor, as numbers. */
function values(glb, index) {
  const accessor = glb.json.accessors[index];
  const view = glb.json.bufferViews[accessor.bufferView];
  const count = arity[accessor.type], size = width[accessor.componentType];
  const stride = view.byteStride ?? count * size;
  const start = (view.byteOffset ?? 0) + (accessor.byteOffset ?? 0);
  const out = new Float64Array(accessor.count * count);
  for (let item = 0; item < accessor.count; item += 1) for (let part = 0; part < count; part += 1) {
    const at = start + item * stride + part * size;
    out[item * count + part] = accessor.componentType === FLOAT ? glb.bin.readFloatLE(at)
      : accessor.componentType === USHORT ? glb.bin.readUInt16LE(at)
        : accessor.componentType === UINT ? glb.bin.readUInt32LE(at)
          : accessor.componentType === SHORT ? glb.bin.readInt16LE(at)
            : accessor.componentType === BYTE ? glb.bin.readInt8(at) : glb.bin.readUInt8(at);
  }
  return out;
}

const floats = list => { const out = Buffer.alloc(list.length * 4); list.forEach((value, index) => out.writeFloatLE(value, index * 4)); return out; };

/** One file being written: its JSON and the bytes its accessors point at, each on a boundary of four. */
class Part {
  constructor() {
    this.json = { asset: { version: '2.0', generator: 'SIPAT Online build-buddy-library' }, scene: 0, scenes: [], nodes: [], accessors: [], bufferViews: [], buffers: [] };
    this.chunks = [];
    this.length = 0;
  }

  accessor(bytes, componentType, type, count, extra = {}, view = {}) {
    const pad = (4 - (this.length % 4)) % 4;
    if (pad) { this.chunks.push(Buffer.alloc(pad)); this.length += pad; }
    this.json.bufferViews.push({ buffer: 0, byteOffset: this.length, byteLength: bytes.length, ...view });
    this.chunks.push(bytes);
    this.length += bytes.length;
    this.json.accessors.push({ bufferView: this.json.bufferViews.length - 1, componentType, count, type, ...extra });
    return this.json.accessors.length - 1;
  }

  write(file) {
    const padded = (bytes, fill) => Buffer.concat([bytes, Buffer.alloc((4 - (bytes.length % 4)) % 4, fill)]);
    const bin = padded(Buffer.concat(this.chunks), 0);
    this.json.buffers = [{ byteLength: bin.length }];
    const text = padded(Buffer.from(JSON.stringify(this.json), 'utf8'), 0x20);
    const head = Buffer.alloc(12 + 8);
    head.writeUInt32LE(0x46546c67, 0);
    head.writeUInt32LE(2, 4);
    head.writeUInt32LE(12 + 8 + text.length + 8 + bin.length, 8);
    head.writeUInt32LE(text.length, 12);
    head.writeUInt32LE(0x4e4f534a, 16);
    const middle = Buffer.alloc(8);
    middle.writeUInt32LE(bin.length, 0);
    middle.writeUInt32LE(0x004e4942, 4);
    const whole = Buffer.concat([head, text, middle, bin]);
    writeFileSync(file, whole);
    return whole;
  }
}

/** The bones, with the meshes named, go to the part; the other meshes of the whole file stay out. */
function copyNodes(source, part, meshNodes, name) {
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
function meshPrint(source, node) {
  const hash = createHash('sha1');
  for (const primitive of source.json.meshes[node.mesh].primitives) {
    for (const [name, index] of [...Object.entries(primitive.attributes).sort(), ['indices', primitive.indices]]) {
      hash.update(name).update(Buffer.from(values(source, index).buffer));
    }
    hash.update(JSON.stringify(source.json.materials[primitive.material].pbrMetallicRoughness.baseColorFactor ?? 'palette'));
  }
  return hash.digest('hex');
}

const deform = new Set();
const texcoords = [];

/** The corners of a mesh and the triangles between them, packed into the part: what comes back is its primitive, without a material. */
function pack(source, part, { position, normal, uv, joint, weight, index }) {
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
function encodePrimitive(source, primitive, part, materials, reshape) {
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

// ---- the company's logo: a patch of its own, on the hard hat and on the badge
//
// No file carries a logo: the screen draws each company's own, on a patch that only says where it goes. A patch is a few
// triangles lying just above the surface, pulled by the same bones as what is under them, with coordinates of their own
// that run from one corner of the logo's picture to the other (see brand.ts and buddyScene.ts).

/** how far above the surface a patch lies */
const patchLift = 0.006;
const minus = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
const along = (a, b, much) => [a[0] + b[0] * much, a[1] + b[1] * much, a[2] + b[2] * much];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const unit = a => { const size = Math.hypot(a[0], a[1], a[2]) || 1; return [a[0] / size, a[1] / size, a[2] / size]; };

/** The triangles of a mesh of a whole file, and what pulls each of its corners. */
function surfaceOf(source, name) {
  const node = source.json.nodes.find(item => item.mesh !== undefined && item.name === name);
  const primitives = node && source.json.meshes[node.mesh].primitives;
  if (primitives?.length !== 1) throw new Error(`${name}: a mesh of one piece was expected`);
  const position = values(source, primitives[0].attributes.POSITION);
  return {
    position, joint: values(source, primitives[0].attributes.JOINTS_0), weight: values(source, primitives[0].attributes.WEIGHTS_0), index: values(source, primitives[0].indices),
    corner: at => [position[at * 3], position[at * 3 + 1], position[at * 3 + 2]],
  };
}

/** Where a ray first touches the surface: how far, on which triangle, how much of each of its corners, and which way it faces there. */
function touch(surface, from, towards) {
  let nearest = null;
  for (let at = 0; at < surface.index.length; at += 3) {
    const first = surface.corner(surface.index[at]);
    const side1 = minus(surface.corner(surface.index[at + 1]), first), side2 = minus(surface.corner(surface.index[at + 2]), first);
    const p = cross(towards, side2), det = dot(side1, p);
    if (Math.abs(det) < 1e-12) continue;
    const t = minus(from, first), u = dot(t, p) / det;
    if (u < 0 || u > 1) continue;
    const q = cross(t, side1), v = dot(towards, q) / det;
    if (v < 0 || u + v > 1) continue;
    const far = dot(side2, q) / det;
    if (far > 0 && (!nearest || far < nearest.far)) nearest = { far, at, share: [1 - u - v, u, v], facing: unit(cross(side1, side2)), point: along(from, towards, far) };
  }
  return nearest;
}

/** The bones that pull a point of a triangle: those of its corners, each by how near the point is to it. */
function pullAt(surface, corners, share) {
  const pulls = new Map();
  corners.forEach((corner, k) => {
    for (let slot = 0; slot < 4; slot += 1) {
      const much = surface.weight[corner * 4 + slot] * share[k];
      if (much > 0) pulls.set(surface.joint[corner * 4 + slot], (pulls.get(surface.joint[corner * 4 + slot]) ?? 0) + much);
    }
  });
  const strongest = [...pulls].sort((a, b) => b[1] - a[1]).slice(0, 4);
  return { joint: [0, 1, 2, 3].map(slot => strongest[slot]?.[0] ?? 0), weight: [0, 1, 2, 3].map(slot => strongest[slot]?.[1] ?? 0) };
}

/**
 * The sticker on the front of the hard hat. A grid is dropped on the dome from the front, so that seen from the front
 * the logo is not bent, however the dome curves under it. It goes from just above the brim up to where the dome turns
 * away from who looks; the ridge, which came down the front as far as the brim, now ends behind it (`behind`).
 */
function hatSticker(source) {
  const dome = surfaceOf(source, 'Hard Hat');
  let left = Infinity, right = -Infinity, low = Infinity, high = -Infinity;
  for (let at = 0; at < dome.position.length; at += 3) {
    left = Math.min(left, dome.position[at]); right = Math.max(right, dome.position[at]);
    low = Math.min(low, dome.position[at + 1]); high = Math.max(high, dome.position[at + 1]);
  }
  const middle = (left + right) / 2, half = 0.2, bottom = low + 0.098;
  const drop = (x, y) => touch(dome, [x, y, 5], [0, 0, -1]);
  let top = bottom;
  // no taller than a label is: on the taller domes it would go on up as a white wall
  for (let y = bottom; y < Math.min(high, bottom + (2 * half) / 1.6); y += 0.004) {
    const there = drop(middle, y);
    if (!there || there.facing[2] < 0.6) break;
    top = y;
  }
  const columns = 8, rows = 6;
  const points = [], pulls = [];
  for (let row = 0; row <= rows; row += 1) for (let column = 0; column <= columns; column += 1) {
    const there = drop(middle + (column / columns - 0.5) * 2 * half, bottom + (row / rows) * (top - bottom));
    if (!there) throw new Error('the sticker of the hard hat falls off the dome');
    points.push(there.point);
    pulls.push(pullAt(dome, [0, 1, 2].map(k => dome.index[there.at + k]), there.share));
  }
  const at = (column, row) => points[Math.max(0, Math.min(rows, row)) * (columns + 1) + Math.max(0, Math.min(columns, column))];
  const patch = { name: 'Logo', position: [], normal: [], uv: [], joint: [], weight: [], index: [], extras: { logo: 'sticker', aspect: (2 * half) / (top - bottom) } };
  for (let row = 0; row <= rows; row += 1) for (let column = 0; column <= columns; column += 1) {
    // which way the patch faces at each point comes from the points around it: smooth, whatever the facets under it
    const facing = unit(cross(minus(at(column + 1, row), at(column - 1, row)), minus(at(column, row + 1), at(column, row - 1))));
    patch.position.push(...along(at(column, row), facing, patchLift));
    patch.normal.push(...facing);
    patch.uv.push(column / columns, 1 - row / rows);
    patch.joint.push(...pulls[row * (columns + 1) + column].joint);
    patch.weight.push(...pulls[row * (columns + 1) + column].weight);
  }
  for (let row = 0; row < rows; row += 1) for (let column = 0; column < columns; column += 1) {
    const corner = row * (columns + 1) + column;
    patch.index.push(corner, corner + 1, corner + columns + 2, corner, corner + columns + 2, corner + columns + 1);
  }
  return { patch, behind: at(columns / 2, rows)[2] - 0.05 };
}

/** The face of the badge: the logo goes on the white card, a little in from its edges. */
function badgeFace(source) {
  const card = surfaceOf(source, 'Badge');
  const count = card.position.length / 3;
  const centre = [0, 1, 2].map(axis => { let sum = 0; for (let item = 0; item < count; item += 1) sum += card.position[item * 3 + axis]; return sum / count; });
  // the triangles that face away from the body are the front of the card
  const outward = unit([centre[0], 0, centre[2]]);
  let facing = [0, 0, 0];
  const front = new Set();
  for (let at = 0; at < card.index.length; at += 3) {
    const first = card.corner(card.index[at]);
    const lying = cross(minus(card.corner(card.index[at + 1]), first), minus(card.corner(card.index[at + 2]), first));
    if (dot(unit(lying), outward) < 0.7) continue;
    facing = along(facing, lying, 1);
    for (let k = 0; k < 3; k += 1) front.add(card.index[at + k]);
  }
  if (!front.size) throw new Error('the badge has no front');
  facing = unit(facing);
  const up = unit(along([0, 1, 0], facing, -facing[1]));
  const across = cross(up, facing);
  const reach = { left: Infinity, right: -Infinity, low: Infinity, high: -Infinity, out: -Infinity };
  for (const corner of front) {
    const from = minus(card.corner(corner), centre);
    reach.left = Math.min(reach.left, dot(from, across)); reach.right = Math.max(reach.right, dot(from, across));
    reach.low = Math.min(reach.low, dot(from, up)); reach.high = Math.max(reach.high, dot(from, up));
    reach.out = Math.max(reach.out, dot(from, facing));
  }
  const edge = 0.08 * (reach.high - reach.low);
  const wide = reach.right - reach.left - 2 * edge, tall = reach.high - reach.low - 2 * edge;
  const patch = { name: 'Logo', position: [], normal: [], uv: [], joint: [], weight: [], index: [2, 3, 1, 2, 1, 0], extras: { logo: 'card', aspect: wide / tall } };
  for (const [u, v] of [[0, 0], [1, 0], [0, 1], [1, 1]]) {
    const flat = along(along(centre, across, reach.left + edge + u * wide), up, reach.high - edge - v * tall);
    // each corner of the patch is pulled as the corner of the card nearest to it
    let nearest = -1, near = Infinity;
    for (const corner of front) { const far = Math.hypot(...minus(card.corner(corner), along(flat, facing, reach.out))); if (far < near) { near = far; nearest = corner; } }
    patch.position.push(...along(flat, facing, reach.out + patchLift));
    patch.normal.push(...facing);
    patch.uv.push(u, v);
    patch.joint.push(...[0, 1, 2, 3].map(slot => card.joint[nearest * 4 + slot]));
    patch.weight.push(...[0, 1, 2, 3].map(slot => card.weight[nearest * 4 + slot]));
  }
  return patch;
}

/** A part with meshes: the skeleton they hang on, the meshes named and, on top of them, the patches for the logo. */
function meshPart(look, names, file, { reshape, patches = [] } = {}) {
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
function movesPart(look, file) {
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

// ---- the palette: a PNG read, made smaller and written again

const crcTable = Array.from({ length: 256 }, (_, n) => { let c = n; for (let k = 0; k < 8; k += 1) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; return c >>> 0; });
const crc = bytes => { let c = 0xffffffff; for (const byte of bytes) c = crcTable[(c ^ byte) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };

function decodePng(data) {
  let at = 8, wide = 0, tall = 0, depth = 0, type = 0, interlace = 0;
  const packed = [];
  while (at < data.length) {
    const size = data.readUInt32BE(at);
    const name = data.toString('latin1', at + 4, at + 8);
    const body = data.subarray(at + 8, at + 8 + size);
    if (name === 'IHDR') { wide = body.readUInt32BE(0); tall = body.readUInt32BE(4); depth = body[8]; type = body[9]; interlace = body[12]; }
    if (name === 'IDAT') packed.push(body);
    at += 12 + size;
  }
  const channels = { 2: 3, 6: 4 }[type];
  if (depth !== 8 || !channels || interlace) throw new Error(`a PNG this script does not read: depth ${depth}, type ${type}`);
  const raw = inflateSync(Buffer.concat(packed));
  const stride = wide * channels;
  const rows = Buffer.alloc(tall * stride);
  for (let y = 0; y < tall; y += 1) {
    const filter = raw[y * (stride + 1)];
    for (let x = 0; x < stride; x += 1) {
      const left = x >= channels ? rows[y * stride + x - channels] : 0;
      const up = y ? rows[(y - 1) * stride + x] : 0;
      const corner = x >= channels && y ? rows[(y - 1) * stride + x - channels] : 0;
      let value = raw[y * (stride + 1) + 1 + x];
      if (filter === 1) value += left;
      else if (filter === 2) value += up;
      else if (filter === 3) value += (left + up) >> 1;
      else if (filter === 4) { const guess = left + up - corner; const a = Math.abs(guess - left), b = Math.abs(guess - up), c = Math.abs(guess - corner); value += a <= b && a <= c ? left : b <= c ? up : corner; }
      rows[y * stride + x] = value & 255;
    }
  }
  // colours only: the palette has nothing see-through
  const rgb = Buffer.alloc(wide * tall * 3);
  for (let pixel = 0; pixel < wide * tall; pixel += 1) rows.copy(rgb, pixel * 3, pixel * channels, pixel * channels + 3);
  return { wide, tall, rgb };
}

function encodePng({ wide, tall, rgb }) {
  const stride = wide * 3;
  const raw = Buffer.alloc(tall * (stride + 1));
  for (let y = 0; y < tall; y += 1) {
    // each row as its difference from the one above: the cells are gradients that run down
    raw[y * (stride + 1)] = y ? 2 : 0;
    for (let x = 0; x < stride; x += 1) raw[y * (stride + 1) + 1 + x] = (rgb[y * stride + x] - (y ? rgb[(y - 1) * stride + x] : 0)) & 255;
  }
  const chunk = (name, body) => {
    const out = Buffer.alloc(12 + body.length);
    out.writeUInt32BE(body.length, 0);
    out.write(name, 4, 'latin1');
    body.copy(out, 8);
    out.writeUInt32BE(crc(out.subarray(4, 8 + body.length)), 8 + body.length);
    return out;
  };
  const header = Buffer.alloc(13);
  header.writeUInt32BE(wide, 0);
  header.writeUInt32BE(tall, 4);
  header.set([8, 2, 0, 0, 0], 8);
  return Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), chunk('IHDR', header), chunk('IDAT', deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

const toLight = Array.from({ length: 256 }, (_, value) => { const c = value / 255; return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4; });
const fromLight = value => Math.round(255 * (value <= 0.0031308 ? value * 12.92 : 1.055 * value ** (1 / 2.4) - 0.055));

/** The picture at `size`, each pixel the average of the light of the ones it stands for. */
function shrink(image, size) {
  const step = image.wide / size;
  if (!Number.isInteger(step) || image.wide !== image.tall) throw new Error(`a palette of ${image.wide}×${image.tall} does not shrink to ${size}`);
  const rgb = Buffer.alloc(size * size * 3);
  for (let y = 0; y < size; y += 1) for (let x = 0; x < size; x += 1) for (let channel = 0; channel < 3; channel += 1) {
    let light = 0;
    for (let dy = 0; dy < step; dy += 1) for (let dx = 0; dx < step; dx += 1) light += toLight[image.rgb[((y * step + dy) * image.wide + x * step + dx) * 3 + channel]];
    rgb[(y * size + x) * 3 + channel] = fromLight(light / (step * step));
  }
  return { wide: size, tall: size, rgb };
}

/** The colour the screen takes at a point of the picture, between its four nearest pixels. */
function sample(image, u, v, channel) {
  const x = Math.max(0, Math.min(image.wide - 1, u * image.wide - 0.5)), y = Math.max(0, Math.min(image.tall - 1, v * image.tall - 0.5));
  const x0 = Math.floor(x), y0 = Math.floor(y), x1 = Math.min(image.wide - 1, x0 + 1), y1 = Math.min(image.tall - 1, y0 + 1);
  const at = (px, py) => image.rgb[(py * image.wide + px) * 3 + channel];
  const above = at(x0, y0) + (at(x1, y0) - at(x0, y0)) * (x - x0), below = at(x0, y1) + (at(x1, y1) - at(x0, y1)) * (x - x0);
  return above + (below - above) * (y - y0);
}

function embeddedPicture(glb) {
  const view = glb.json.bufferViews[glb.json.images[0].bufferView];
  return glb.bin.subarray(view.byteOffset ?? 0, (view.byteOffset ?? 0) + view.byteLength);
}

// ---- the library

const looks = readdirSync(sourceDir).filter(name => name.endsWith('.glb')).sort().map(name => {
  const found = /^(homem|mulher|sem-genero)-(fabrica|escritorio)-(.+)\.glb$/.exec(name);
  if (!found) throw new Error(`${name}: a look is named <kind>-<uniform>-<tone>.glb`);
  return { name, kind: found[1], outfit: found[2], tone: found[3], glb: readGlb(join(sourceDir, name)) };
});
if (!looks.length) throw new Error(`no whole files in ${sourceDir}`);
const unique = list => [...new Set(list)];
const kinds = unique(looks.map(look => look.kind)), outfits = unique(looks.map(look => look.outfit)), tones = unique(looks.map(look => look.tone));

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

const isHat = name => name.startsWith('Hard Hat');
const isHead = name => name.endsWith('_Head');
const meshNames = (look, wanted) => look.glb.json.nodes.filter(node => node.mesh !== undefined && wanted(node.name)).map(node => node.name);
/** The same meshes in every one of these whole files, or it is not one part. */
function shared(group, wanted, what) {
  const print = look => JSON.stringify(look.glb.json.nodes.filter(node => node.mesh !== undefined && wanted(node.name)).map(node => [node.name, meshPrint(look.glb, node)]));
  for (const look of group) if (print(look) !== print(group[0])) throw new Error(`${what}: ${look.name} is not like ${group[0].name}`);
  return group[0];
}

// the colours: one palette for each uniform and tone, whatever the kind
const palettes = [];
for (const outfit of outfits) for (const tone of tones) {
  const group = looks.filter(look => look.outfit === outfit && look.tone === tone);
  const picture = embeddedPicture(group[0].glb);
  for (const look of group) if (sha(embeddedPicture(look.glb)) !== sha(picture)) throw new Error(`paleta-${outfit}-${tone}: ${look.name} is not painted like ${group[0].name}`);
  palettes.push({ outfit, tone, picture, small: shrink(decodePng(picture), paletteSize) });
}

// ---- the heads that come alone
//
// A head made after the library comes in scripts/buddy-source/cabecas, skinned to the skeleton of the library:
//
//   <id>-capacete.glb   the head as it is under the hard hat, and the hard hat fitted to it (Hard Hat, Hard Hat Ridge)
//   <id>.glb            the head without the hard hat, only when it is another mesh (hair the hat would press down)
//
// Such a file needs no body and no animations: the skeleton and the meshes named are all that is read of it. What a
// head has to be to fit is checked before anything is written, and a mistake stops the build saying which file and
// why, instead of showing up later as a character with its hair on its shoulder.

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

const heads = new Map();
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
const headPrint = look => JSON.stringify(look.glb.json.nodes.filter(node => node.mesh !== undefined && isHead(node.name)).map(node => [node.name, meshPrint(look.glb, node)]));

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
