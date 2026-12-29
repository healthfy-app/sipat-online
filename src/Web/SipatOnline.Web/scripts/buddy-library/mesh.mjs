/** A piece as one surface: each of its places once, however many vertices are there, and what each is joined to. */

/** `apart` keeps two vertices of the same place that face different ways (the two sides of a sharp edge) as two places. */
export function surfaceOf(piece, { apart = false, vertices = null } = {}) {
  const count = piece.position.length / 3, places = new Map(), first = [], of = new Int32Array(count).fill(-1);
  const used = vertices ?? new Set(piece.index);
  for (const vertex of used) {
    let key = '';
    for (let axis = 0; axis < 3; axis += 1) key += `${Math.round(piece.position[vertex * 3 + axis] * 1e5)},`;
    if (apart) for (let axis = 0; axis < 3; axis += 1) key += `${Math.round(piece.normal[vertex * 3 + axis] * 24)},`;
    if (!places.has(key)) { places.set(key, first.length); first.push(vertex); }
    of[vertex] = places.get(key);
  }
  const size = first.length, at = new Float64Array(size * 3), facing = new Float64Array(size * 3);
  first.forEach((vertex, place) => { for (let axis = 0; axis < 3; axis += 1) at[place * 3 + axis] = piece.position[vertex * 3 + axis]; });
  for (const vertex of used) for (let axis = 0; axis < 3; axis += 1) facing[of[vertex] * 3 + axis] += piece.normal[vertex * 3 + axis];
  for (let place = 0; place < size; place += 1) {
    const long = Math.hypot(facing[place * 3], facing[place * 3 + 1], facing[place * 3 + 2]) || 1;
    for (let axis = 0; axis < 3; axis += 1) facing[place * 3 + axis] /= long;
  }
  const near = Array.from({ length: size }, () => new Set()), faces = [];
  for (let corner = 0; corner < piece.index.length; corner += 3) {
    const [a, b, c] = [of[piece.index[corner]], of[piece.index[corner + 1]], of[piece.index[corner + 2]]];
    if (a < 0 || b < 0 || c < 0 || a === b || b === c || c === a) continue;
    faces.push([a, b, c]);
    near[a].add(b).add(c); near[b].add(a).add(c); near[c].add(a).add(b);
  }
  return { size, at, facing, of, faces, near: near.map(set => Int32Array.from(set)) };
}
