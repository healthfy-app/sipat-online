import type { Piece } from './libraryFormat';

/**
 * Four triangles in place of each: a head or a lock of hair comes with few, which is quick to download, and up close its
 * outline would be cut straight between one vertex and the next. The new vertices lie on the curve the normals tell.
 * It is for who is seen large, on a device that keeps up with it: in a small picture nobody sees the difference.
 */

/** how much of the curve is followed: 0 is straight, 1 is all of it */
const bent = 0.7;

/**
 * Vertices that are at the same place face the same way here, so that the surface does not open where they meet; `edge`
 * says which are the two sides of a sharp one.
 */
function facings({ position, normal }: Piece): { facing: Float32Array; edge: Uint8Array } {
  const places = new Map<string, number[]>();
  for (let at = 0; at < position.length; at += 3) {
    const key = `${position[at]} ${position[at + 1]} ${position[at + 2]}`, there = places.get(key);
    if (there) there.push(at); else places.set(key, [at]);
  }
  const facing = Float32Array.from(normal), edge = new Uint8Array(position.length / 3);
  for (const there of places.values()) {
    if (there.length < 2) continue;
    let [x, y, z] = [0, 0, 0];
    for (const at of there) { x += normal[at]; y += normal[at + 1]; z += normal[at + 2]; }
    const size = Math.hypot(x, y, z) || 1;
    if (size / there.length < 0.93) for (const at of there) edge[at / 3] = 1;
    for (const at of there) { facing[at] = x / size; facing[at + 1] = y / size; facing[at + 2] = z / size; }
  }
  return { facing, edge };
}

function divided(piece: Piece): Piece {
  const { position, normal, index, strand } = piece, count = position.length / 3, { facing, edge } = facings(piece);
  const between = new Map<number, number>(), pairs: number[] = [];
  const half = (a: number, b: number) => {
    const key = a < b ? a * 65536 + b : b * 65536 + a, known = between.get(key);
    if (known !== undefined) return known;
    const place = count + pairs.length / 2;
    pairs.push(a, b);
    between.set(key, place);
    return place;
  };
  const corners = new Uint16Array(index.length * 4);
  for (let at = 0; at < index.length; at += 3) {
    const a = index[at], b = index[at + 1], c = index[at + 2], ab = half(a, b), bc = half(b, c), ca = half(c, a);
    corners.set([a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca], at * 4);
  }
  const all = count + pairs.length / 2;
  // past what two bytes can count, it stays as it is
  if (all > 65535) return piece;
  const grown = <T extends Float32Array | Uint8Array>(from: T, wide: number, mixed: (a: number, b: number) => number): T => {
    const into = new (from.constructor as new (size: number) => T)(all * wide);
    into.set(from);
    for (let at = count; at < all; at += 1) {
      const a = pairs[(at - count) * 2] * wide, b = pairs[(at - count) * 2 + 1] * wide;
      for (let part = 0; part < wide; part += 1) into[at * wide + part] = mixed(from[a + part], from[b + part]);
    }
    return into;
  };
  const middle = (a: number, b: number) => (a + b) / 2;
  const places = grown(position, 3, middle), normals = grown(normal, 3, middle);
  for (let at = count; at < all; at += 1) {
    const a = pairs[(at - count) * 2] * 3, b = pairs[(at - count) * 2 + 1] * 3, here = at * 3;
    // each end says how far off its own plane the middle is; what goes away from a sharp edge belongs to one side of it
    const sharp = edge[a / 3] && edge[b / 3], side = (end: number, axis: number) => (edge[end / 3] && !sharp ? normal : facing)[end + axis];
    const away = (end: number) => [0, 1, 2].reduce((sum, axis) => sum + (places[here + axis] - position[end + axis]) * side(end, axis), 0);
    const fromA = away(a), fromB = away(b);
    const size = Math.hypot(normals[here], normals[here + 1], normals[here + 2]) || 1;
    for (let axis = 0; axis < 3; axis += 1) {
      places[here + axis] -= bent * (fromA * side(a, axis) + fromB * side(b, axis)) / 2;
      normals[here + axis] /= size;
    }
  }
  const paint = grown(piece.paint, 4, middle), finish = grown(piece.finish, 4, middle);
  // which paint it is, and what it is, are numbers of a list: halfway between two of them is another thing
  for (let at = count; at < all; at += 1) {
    const from = pairs[(at - count) * 2] * 4;
    paint[at * 4] = piece.paint[from];
    paint[at * 4 + 1] = piece.paint[from + 1];
    finish[at * 4 + 3] = piece.finish[from + 3];
  }
  return {
    ...piece, position: places, normal: normals, paint, finish, index: corners,
    tint: grown(piece.tint, 4, middle), grip: grown(piece.grip, 4, middle),
    strand: strand && { place: grown(strand.place, 2, middle), way: grown(strand.way, 3, middle) },
    halves: Uint16Array.from(pairs),
  };
}

const made = new WeakMap<Piece, Piece>();

/** The finer one of a piece, worked out once however many characters wear it. */
export function finer(piece: Piece): Piece {
  const known = made.get(piece);
  if (known) return known;
  const fine = divided(piece);
  made.set(piece, fine);
  return fine;
}

/** What was said of each vertex of a piece, for the finer one too. */
export function finerMask(mask: Uint8Array, halves: Uint16Array | undefined): Uint8Array {
  if (!halves) return mask;
  const all = new Uint8Array(mask.length + halves.length / 2);
  all.set(mask);
  for (let at = 0; at < halves.length; at += 2) all[mask.length + at / 2] = (mask[halves[at]] + mask[halves[at + 1]]) / 2;
  return all;
}
