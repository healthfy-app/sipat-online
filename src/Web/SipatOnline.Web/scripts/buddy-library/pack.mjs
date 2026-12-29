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

/** The direction on that square, as the app reads it back. */
function unflat([across, up]) {
  let x = across / reach, y = up / reach;
  const z = 1 - Math.abs(x) - Math.abs(y);
  if (z < 0) [x, y] = [(1 - Math.abs(y)) * (x < 0 ? -1 : 1), (1 - Math.abs(x)) * (y < 0 ? -1 : 1)];
  const size = Math.hypot(x, y, z) || 1;
  return [x / size, y / size, z / size];
}

/** Two directions on a surface that faces this way: libraryFormat.ts has the same. */
export function sidesOf(x, y, z) {
  const sign = z < 0 ? -1 : 1, a = -1 / (sign + z), b = x * y * a;
  return [1 + sign * x * x * a, sign * b, -sign * x, b, sign + y * y * a, -y];
}

/** The vertices in the order the triangles first ask for them; the ones nobody asks for are left behind. */
export function inOrder(piece) {
  const place = new Map();
  const index = piece.index.map(vertex => { if (!place.has(vertex)) place.set(vertex, place.size); return place.get(vertex); });
  return { index, order: [...place.keys()] };
}

/** `round` is what has no sharp edge, and is made finer when it is shown (finer.ts). */
export function packMesh({ name, kind, piece, aspect, round }) {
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
  if (piece.strand) {
    const { across, along, way, sure } = piece.strand;
    planes.push(...differences(count, at => Math.round(across[order[at]] * steps)), ...differences(count, at => Math.round(along[order[at]] * steps)), byteDifferences(count, at => {
      // the way a lock goes is an angle on the surface: 0 to 255 is once around
      const s = sidesOf(...unflat(flats[at])), [x, y, z] = way.subarray(order[at] * 3, order[at] * 3 + 3);
      return Math.round(Math.atan2(x * s[3] + y * s[4] + z * s[5], x * s[0] + y * s[1] + z * s[2]) / (2 * Math.PI) * 256) & 255;
    }), byteDifferences(count, at => Math.round(sure[order[at]] * 255)));
  }
  if (piece.joint) {
    for (let slot = 0; slot < 4; slot += 1) {
      planes.push(Uint8Array.from(order, vertex => piece.joint[vertex * 4 + slot]), byteDifferences(count, at => Math.round(piece.weight[order[at] * 4 + slot] * 255)));
    }
  }
  return { entry: { name, kind, vertices: count, corners: index.length, ...(piece.joint && { pulled: true }), ...(piece.strand && { stranded: true }), ...(round && { round }), ...(aspect && { aspect: Number(aspect.toFixed(3)) }) }, planes };
}

/** A byte for each vertex of the skin, in the order the skin was written in: hair or beard painted on it, or the shade of what is in the file. */
export const packMask = (name, mask, order, kind = 'mask') => ({ entry: { name, kind, vertices: order.length }, planes: [byteDifferences(order.length, at => mask[order[at]])] });

export const packShape = (name, values) => ({ entry: { name, kind: 'shape', vertices: values.length }, planes: differences(values.length, at => Math.round(values[at] * fine)) });

export function packFile(packed) {
  const contents = Buffer.from(JSON.stringify(packed.map(({ entry }) => entry)));
  const length = Buffer.alloc(4);
  length.writeUInt32LE(contents.length);
  return Buffer.concat([length, contents, ...packed.flatMap(({ planes }) => planes)]);
}
