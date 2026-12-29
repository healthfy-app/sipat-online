/**
 * How much of the light around gets to each place of a piece: little in a fold, between two locks of hair, or where the
 * collar meets the neck. It is worked out here, once, by looking around from each place; on the screen it costs nothing.
 */
import { surfaceOf } from './mesh.mjs';

const leaf = 4;

/** The triangles of some pieces, in boxes inside boxes: what a line of sight does not cross is not looked at. */
function boxesOf(pieces) {
  const corners = [];
  for (const piece of pieces) for (const vertex of piece.index) corners.push(piece.position[vertex * 3], piece.position[vertex * 3 + 1], piece.position[vertex * 3 + 2]);
  const count = corners.length / 9, order = Int32Array.from({ length: count }, (_, at) => at);
  const middle = axis => triangle => corners[triangle * 9 + axis] + corners[triangle * 9 + 3 + axis] + corners[triangle * 9 + 6 + axis];
  const box = [], from = [], many = [];
  const build = (start, end) => {
    const place = from.length, low = [9, 9, 9], high = [-9, -9, -9];
    for (let at = start; at < end; at += 1) for (let k = 0; k < 9; k += 1) { const value = corners[order[at] * 9 + k]; if (value < low[k % 3]) low[k % 3] = value; if (value > high[k % 3]) high[k % 3] = value; }
    box.push(...low, ...high); from.push(start); many.push(end - start);
    if (end - start <= leaf) return place;
    const widest = [0, 1, 2].reduce((best, axis) => (high[axis] - low[axis] > high[best] - low[best] ? axis : best), 0), by = middle(widest);
    order.subarray(start, end).sort((a, b) => by(a) - by(b));
    const half = (start + end) >> 1;
    many[place] = 0;
    build(start, half);
    from[place] = build(half, end);
    return place;
  };
  if (count) build(0, count);
  const laid = new Float64Array(count * 9);
  order.forEach((triangle, at) => { for (let k = 0; k < 9; k += 1) { const value = corners[triangle * 9 + k]; laid[at * 9 + k] = k < 3 ? value : value - corners[triangle * 9 + k % 3]; } });
  return { box: Float64Array.from(box), from: Int32Array.from(from), many: Int32Array.from(many), laid };
}

const waiting = new Int32Array(128);
/** Whether something is in the way, from here in this direction, no farther than `far`. */
function blocked({ box, from, many, laid }, px, py, pz, dx, dy, dz, far) {
  const ix = 1 / (dx || 1e-12), iy = 1 / (dy || 1e-12), iz = 1 / (dz || 1e-12);
  let left = from.length ? 1 : 0;
  waiting[0] = 0;
  while (left) {
    const place = waiting[left -= 1], b = place * 6;
    let near = 0, end = far, a = (box[b] - px) * ix, c = (box[b + 3] - px) * ix;
    if (a > c) { const t = a; a = c; c = t; } if (a > near) near = a; if (c < end) end = c;
    a = (box[b + 1] - py) * iy; c = (box[b + 4] - py) * iy;
    if (a > c) { const t = a; a = c; c = t; } if (a > near) near = a; if (c < end) end = c;
    a = (box[b + 2] - pz) * iz; c = (box[b + 5] - pz) * iz;
    if (a > c) { const t = a; a = c; c = t; } if (a > near) near = a; if (c < end) end = c;
    if (near > end) continue;
    if (!many[place]) { waiting[left] = from[place]; waiting[left + 1] = place + 1; left += 2; continue; }
    for (let t = from[place] * 9, last = t + many[place] * 9; t < last; t += 9) {
      const e1x = laid[t + 3], e1y = laid[t + 4], e1z = laid[t + 5], e2x = laid[t + 6], e2y = laid[t + 7], e2z = laid[t + 8];
      const hx = dy * e2z - dz * e2y, hy = dz * e2x - dx * e2z, hz = dx * e2y - dy * e2x, det = e1x * hx + e1y * hy + e1z * hz;
      if (det > -1e-14 && det < 1e-14) continue;
      const inv = 1 / det, sx = px - laid[t], sy = py - laid[t + 1], sz = pz - laid[t + 2], u = (sx * hx + sy * hy + sz * hz) * inv;
      if (u < 0 || u > 1) continue;
      const qx = sy * e1z - sz * e1y, qy = sz * e1x - sx * e1z, qz = sx * e1y - sy * e1x, v = (dx * qx + dy * qy + dz * qz) * inv;
      if (v < 0 || u + v > 1) continue;
      const hit = (e2x * qx + e2y * qy + e2z * qz) * inv;
      if (hit > 0 && hit < far) return true;
    }
  }
  return false;
}

/** The same directions for every place, spread evenly: what one place sees and the next does not is a real edge, and never chance. */
const looks = Array.from({ length: 112 }, (_, at) => {
  const up = 1 - (2 * at + 1) / 112, around = at * 2.399963229728653, wide = Math.sqrt(1 - up * up);
  // what is near counts more than what is far: some look only a little way
  return [Math.cos(around) * wide, up, Math.sin(around) * wide, 0.12 + 0.88 * ((at * 0.618034) % 1) ** 1.3];
});

/** From 0 (nothing gets there) to 1 (all of it), for each place of the surface. */
export function openness(surface, obstacles, { reach, lift = 0.003, smooth = 2 }) {
  const boxes = boxesOf(obstacles), { size, at, facing, near } = surface;
  let open = new Float64Array(size);
  for (let place = 0; place < size; place += 1) {
    const nx = facing[place * 3], ny = facing[place * 3 + 1], nz = facing[place * 3 + 2];
    const px = at[place * 3] + nx * lift, py = at[place * 3 + 1] + ny * lift, pz = at[place * 3 + 2] + nz * lift;
    let all = 0, free = 0;
    for (const [dx, dy, dz, far] of looks) {
      const straight = dx * nx + dy * ny + dz * nz;
      if (straight <= 0.03) continue;
      all += straight;
      if (!blocked(boxes, px, py, pz, dx, dy, dz, far * reach)) free += straight;
    }
    open[place] = all ? free / all : 1;
  }
  for (let round = 0; round < smooth; round += 1) {
    open = open.map((value, place) => { let sum = 0; for (const next of near[place]) sum += open[next]; return near[place].length ? value * 0.5 + 0.5 * sum / near[place].length : value; });
  }
  return open;
}

/** As the light is written on a vertex: on the screen it is raised to 2.2. */
const written = open => open ** (1 / 2.2);

/**
 * The piece with its shade: what it had drawn on it stays, as strong as `kept` says, and what gets to it is over that.
 * `beside` is what else is in the way (the head, over the shoulders).
 */
export function shaded(piece, { beside = [], reach, kept = 0.5, floor = 0.12 }) {
  const surface = surfaceOf(piece, { apart: true }), open = openness(surface, [piece, ...beside], { reach });
  // what is tucked into a hem is dark, but nobody sees it: the cloth above it is only as dark as it is itself
  const hidden = new Set([...piece.tucked?.keys() ?? []].map(vertex => surface.of[vertex]));
  for (let round = 0; round < 3; round += 1) for (const place of hidden) {
    const seen = place < 0 ? [] : [...surface.near[place]].filter(next => !hidden.has(next));
    if (seen.length) { open[place] = 0.8 * seen.reduce((sum, next) => sum + open[next], 0) / seen.length; hidden.delete(place); }
  }
  const paint = Uint8Array.from(piece.paint);
  for (let vertex = 0; vertex < surface.of.length; vertex += 1) {
    if (surface.of[vertex] < 0) continue;
    const had = (piece.paint[vertex * 4 + 2] / 128) ** kept;
    paint[vertex * 4 + 2] = Math.max(0, Math.min(255, Math.round(128 * had * written(floor + (1 - floor) * open[surface.of[vertex]]))));
  }
  return { ...piece, paint };
}

/** How much a piece darkens the skin under it and beside it: a byte for each vertex of the skin, 0 where it does not. */
export function castOn(skin, piece, { reach }) {
  const surface = surfaceOf(skin), open = openness(surface, [piece], { reach, lift: 0.004, smooth: 3 });
  return Uint8Array.from(surface.of, place => (place < 0 ? 0 : Math.round(255 * (1 - open[place]))));
}
