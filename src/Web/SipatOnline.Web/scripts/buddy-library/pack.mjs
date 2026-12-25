/**
 * How a file of the library is written; libraryFormat.ts, in the app, reads it back.
 *
 * It starts with what is in it, in JSON, and its length before it (four bytes). Then come the numbers of each piece, in
 * planes: all the first bytes, then all the second ones. Each number is how far it is from the one before, and the
 * vertices are in the order the triangles ask for them, so that neighbours come together: written like this, the same
 * mesh is half the size once the server squeezes it.
 */

/** steps in a metre: a quarter of a millimetre */
const steps = 4096;
/** the sides of the square a normal is laid on, from the middle: ten bits */
const reach = 511;
/** steps in a metre of the shape of a face, which is a thin difference */
const fine = 16384;

const folded = number => (number < 0 ? -number * 2 - 1 : number * 2);

/** Numbers of two bytes, each as how far it is from the one before. */
function differences(count, valueAt) {
  const high = new Uint8Array(count), low = new Uint8Array(count);
  let last = 0;
  for (let at = 0; at < count; at += 1) {
    const value = valueAt(at), step = folded(value - last);
    if (step > 0xffff) throw new Error('two neighbours are too far apart to be written');
    last = value;
    high[at] = step >> 8;
    low[at] = step & 255;
  }
  return [high, low];
}

function byteDifferences(count, valueAt) {
  const plane = new Uint8Array(count);
  let last = 0;
  for (let at = 0; at < count; at += 1) { const value = valueAt(at); plane[at] = value - last; last = value; }
  return plane;
}

/** A direction on a square: an octahedron opened flat. */
function flat(x, y, z) {
  const size = Math.abs(x) + Math.abs(y) + Math.abs(z) || 1;
  const across = x / size, up = y / size;
  if (z >= 0) return [Math.round(across * reach), Math.round(up * reach)];
  return [Math.round((1 - Math.abs(up)) * (across < 0 ? -1 : 1) * reach), Math.round((1 - Math.abs(across)) * (up < 0 ? -1 : 1) * reach)];
}

/** The vertices in the order the triangles first ask for them; the ones nobody asks for are left behind. */
export function inOrder(piece) {
  const place = new Map();
  const index = piece.index.map(vertex => { if (!place.has(vertex)) place.set(vertex, place.size); return place.get(vertex); });
  return { index, order: [...place.keys()] };
}

export function packMesh({ name, kind, piece, aspect }) {
  const { index, order } = inOrder(piece);
  const count = order.length;
  const planes = [];
  for (let axis = 0; axis < 3; axis += 1) planes.push(...differences(count, at => Math.round(piece.position[order[at] * 3 + axis] * steps)));
  const flats = order.map(vertex => flat(piece.normal[vertex * 3], piece.normal[vertex * 3 + 1], piece.normal[vertex * 3 + 2]));
  for (let side = 0; side < 2; side += 1) planes.push(...differences(count, at => flats[at][side]));
  for (const group of [piece.paint, piece.finish, piece.tint, piece.grip]) {
    for (let part = 0; part < 4; part += 1) planes.push(byteDifferences(count, at => group[order[at] * 4 + part]));
  }
  // a triangle most often asks for the next new vertex, or for one it has just seen
  let next = 0;
  const back = Array.from(index, vertex => { const behind = next - vertex; if (vertex === next) next += 1; return behind; });
  planes.push(Uint8Array.from(back, behind => behind >> 8), Uint8Array.from(back, behind => behind & 255));
  if (piece.joint) {
    for (let slot = 0; slot < 4; slot += 1) {
      planes.push(Uint8Array.from(order, vertex => piece.joint[vertex * 4 + slot]), byteDifferences(count, at => Math.round(piece.weight[order[at] * 4 + slot] * 255)));
    }
  }
  return { entry: { name, kind, vertices: count, corners: index.length, ...(piece.joint && { pulled: true }), ...(aspect && { aspect: Number(aspect.toFixed(3)) }) }, planes };
}

/** A byte for each vertex of the skin, in the order the skin was written in. */
export const packMask = (name, mask, order) => ({ entry: { name, kind: 'mask', vertices: order.length }, planes: [byteDifferences(order.length, at => mask[order[at]])] });

export const packShape = (name, values) => ({ entry: { name, kind: 'shape', vertices: values.length }, planes: differences(values.length, at => Math.round(values[at] * fine)) });

export function packFile(packed) {
  const contents = Buffer.from(JSON.stringify(packed.map(({ entry }) => entry)));
  const length = Buffer.alloc(4);
  length.writeUInt32LE(contents.length);
  return Buffer.concat([length, contents, ...packed.flatMap(({ planes }) => planes)]);
}
