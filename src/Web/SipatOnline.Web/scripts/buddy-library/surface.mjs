/** A little geometry: where a ray meets a piece, and what pulls that point. */

export const minus = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
export const along = (a, b, much) => [a[0] + b[0] * much, a[1] + b[1] * much, a[2] + b[2] * much];
export const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
export const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
export const unit = a => { const size = Math.hypot(a[0], a[1], a[2]) || 1; return [a[0] / size, a[1] / size, a[2] / size]; };

export const cornerOf = (piece, vertex) => [piece.position[vertex * 3], piece.position[vertex * 3 + 1], piece.position[vertex * 3 + 2]];

/** Where a ray first touches the piece: the point, its triangle and how much of each corner is in it; null when it misses. */
export function touch(piece, from, towards) {
  let nearest = null;
  for (let at = 0; at < piece.index.length; at += 3) {
    const first = cornerOf(piece, piece.index[at]);
    const side1 = minus(cornerOf(piece, piece.index[at + 1]), first), side2 = minus(cornerOf(piece, piece.index[at + 2]), first);
    const p = cross(towards, side2), det = dot(side1, p);
    if (Math.abs(det) < 1e-12) continue;
    const t = minus(from, first), u = dot(t, p) / det;
    if (u < 0 || u > 1) continue;
    const q = cross(t, side1), v = dot(towards, q) / det;
    if (v < 0 || u + v > 1) continue;
    const far = dot(side2, q) / det;
    if (far > 0 && (!nearest || far < nearest.far)) nearest = { far, at, share: [1 - u - v, u, v], point: along(from, towards, far) };
  }
  return nearest;
}

/** The bones that pull a point of a triangle: those of its corners, each by how near the point is to it. */
export function pullAt(piece, corners, share) {
  const pulls = new Map();
  corners.forEach((corner, k) => {
    for (let slot = 0; slot < 4; slot += 1) {
      const much = piece.weight[corner * 4 + slot] * share[k];
      if (much > 0) pulls.set(piece.joint[corner * 4 + slot], (pulls.get(piece.joint[corner * 4 + slot]) ?? 0) + much);
    }
  });
  const strongest = [...pulls].sort((a, b) => b[1] - a[1]).slice(0, 4);
  return { joint: [0, 1, 2, 3].map(slot => strongest[slot]?.[0] ?? 0), weight: [0, 1, 2, 3].map(slot => strongest[slot]?.[1] ?? 0) };
}

/** The piece without the triangles `gone` says yes to. */
export function without(piece, gone) {
  const index = [];
  for (let at = 0; at < piece.index.length; at += 3) {
    const corners = [piece.index[at], piece.index[at + 1], piece.index[at + 2]];
    if (!gone(corners)) index.push(...corners);
  }
  return { ...piece, index: Uint32Array.from(index) };
}

/** The separate bodies a piece is made of, each as its triangles: what touches at a corner is one body. */
export function bodiesOf(piece) {
  const at = vertex => cornerOf(piece, vertex).map(value => Math.round(value * 1e5)).join();
  const first = new Map(), above = new Map();
  const root = key => { let top = key; while (above.get(top) !== top) top = above.get(top); above.set(key, top); return top; };
  const triangles = [];
  for (let corner = 0; corner < piece.index.length; corner += 3) {
    const triangle = [piece.index[corner], piece.index[corner + 1], piece.index[corner + 2]];
    const keys = triangle.map(at);
    keys.forEach(key => { if (!above.has(key)) above.set(key, key); });
    above.set(root(keys[1]), root(keys[0]));
    above.set(root(keys[2]), root(keys[0]));
    triangles.push([triangle, keys[0]]);
  }
  for (const [triangle, key] of triangles) first.set(root(key), [...(first.get(root(key)) ?? []), triangle]);
  return [...first.values()];
}
