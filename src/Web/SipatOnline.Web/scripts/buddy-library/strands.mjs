/**
 * Which way each lock of hair runs, and how far across it and along it each point is: what the threads of the hair are
 * drawn by, and what the light slides along. The source has only the form of the locks, and the form says it: a lock is
 * round across and straight along.
 *
 *   across, along   in metres; `across` goes around, so where it has gone all the way around a head it starts again
 *   way             the direction itself
 *   sure            from 0 to 1: where locks that go different ways meet, there is no thread that one can follow
 */
import { surfaceOf } from './mesh.mjs';
import { sidesOf } from './pack.mjs';

/** after how much across the threads are the same again: the square of hair in grain.ts */
export const threads = 0.1;

const eased = at => { const t = Math.max(0, Math.min(1, at)); return t * t * (3 - 2 * t); };

/** The bodies of a surface, each as its places. */
function bodiesIn({ size, near }) {
  const body = new Int32Array(size).fill(-1), all = [];
  for (let start = 0; start < size; start += 1) {
    if (body[start] >= 0) continue;
    const places = [start];
    body[start] = all.length;
    for (const place of places) for (const next of near[place]) if (body[next] < 0) { body[next] = all.length; places.push(next); }
    all.push(places);
  }
  return all;
}

/** Where hair goes when its form does not say it: `towards` tells it for each point; left out, it falls from the top of its body, down and away from it. */
function falling({ at, facing }, places, towards) {
  const top = places.reduce((best, place) => (at[place * 3 + 1] > at[best * 3 + 1] ? place : best), places[0]);
  const from = [at[top * 3], at[top * 3 + 1], at[top * 3 + 2]], fall = new Map();
  for (const place of places) {
    const here = [at[place * 3], at[place * 3 + 1], at[place * 3 + 2]];
    let [x, y, z] = towards ? towards(here) : [here[0] - from[0], here[1] - from[1] - 0.02, here[2] - from[2]];
    const nx = facing[place * 3], ny = facing[place * 3 + 1], nz = facing[place * 3 + 2], into = x * nx + y * ny + z * nz;
    x -= nx * into; y -= ny * into; z -= nz * into;
    const long = Math.hypot(x, y, z) || 1;
    fall.set(place, [x / long, y / long, z / long]);
  }
  return fall;
}

/** How the surface bends at a place: the way it bends least, and how sure that is (0 on a ball, 1 on a round bar). */
function straightest({ at, facing, near }, place) {
  const nx = facing[place * 3], ny = facing[place * 3 + 1], nz = facing[place * 3 + 2], s = sidesOf(nx, ny, nz);
  let xx = 0, xy = 0, yy = 0, a = 0, b = 0, c = 0;
  // the bend [p q; q r] that best says how the facing changes from here to each neighbour
  for (const next of near[place]) {
    const e = [0, 1, 2].map(axis => at[next * 3 + axis] - at[place * 3 + axis]), n = [0, 1, 2].map(axis => facing[next * 3 + axis] - facing[place * 3 + axis]);
    const x = e[0] * s[0] + e[1] * s[1] + e[2] * s[2], y = e[0] * s[3] + e[1] * s[4] + e[2] * s[5];
    const u = n[0] * s[0] + n[1] * s[1] + n[2] * s[2], v = n[0] * s[3] + n[1] * s[4] + n[2] * s[5], w = 1 / (x * x + y * y + 1e-9);
    xx += w * x * x; xy += w * x * y; yy += w * y * y;
    a += w * x * u; b += w * (y * u + x * v); c += w * y * v;
  }
  // [xx xy 0; xy xx+yy xy; 0 xy yy] [p q r] = [a b c]
  const m = xx * ((xx + yy) * yy - xy * xy) - xy * xy * yy;
  if (Math.abs(m) < 1e-12) return { way: [s[0], s[1], s[2]], sure: 0 };
  const mid = xx + yy, p = (a * (mid * yy - xy * xy) - xy * (b * yy - c * xy)) / m, q = (xx * (b * yy - c * xy) - a * xy * yy) / m, r = (xx * (mid * c - xy * b) - xy * (xy * c) + a * xy * xy) / m;
  const half = (p + r) / 2, off = Math.hypot((p - r) / 2, q), k1 = half + off, k2 = half - off;
  // the direction of the smallest bend, whichever its sign
  const least = Math.abs(k1) < Math.abs(k2) ? k1 : k2, most = Math.abs(k1) < Math.abs(k2) ? k2 : k1;
  let x = q, y = least - p;
  if (Math.hypot(x, y) < 1e-9) { x = least - r; y = q; }
  if (Math.hypot(x, y) < 1e-9) { x = 1; y = 0; }
  const long = Math.hypot(x, y);
  return {
    way: [0, 1, 2].map(axis => (x * s[axis] + y * s[3 + axis]) / long),
    sure: (Math.abs(most) - Math.abs(least)) / (Math.abs(most) + Math.abs(least) + 1e-6) * eased((Math.abs(most) - 2) / 14),
  };
}

/** A heap of places, the nearest first. */
function queue() {
  const all = [];
  return {
    get size() { return all.length; },
    push(cost, place) { let at = all.push([cost, place]) - 1; while (at && all[(at - 1) >> 1][0] > cost) { all[at] = all[(at - 1) >> 1]; at = (at - 1) >> 1; } all[at] = [cost, place]; },
    pop() {
      const top = all[0], last = all.pop();
      if (all.length) { let at = 0; for (;;) { let kid = at * 2 + 1; if (kid >= all.length) break; if (kid + 1 < all.length && all[kid + 1][0] < all[kid][0]) kid += 1; if (all[kid][0] >= last[0]) break; all[at] = all[kid]; at = kid; } all[at] = last; }
      return top;
    },
  };
}

/** The way each place of a body goes, from what its form says and what its neighbours do. */
function combed(surface, places, fall, trust) {
  const { size, facing, near } = surface, told = new Map(), own = new Float64Array(size * 6);
  const put = (into, place, [x, y, z], much) => { const p = place * 6; into[p] += much * x * x; into[p + 1] += much * x * y; into[p + 2] += much * x * z; into[p + 3] += much * y * y; into[p + 4] += much * y * z; into[p + 5] += much * z * z; };
  for (const place of places) {
    const { way, sure } = straightest(surface, place), f = fall.get(place);
    // a ridge that lies right across where the hair goes is a wave of it, or its hem, and no lock
    const lock = sure * trust * eased((Math.abs(way[0] * f[0] + way[1] * f[1] + way[2] * f[2]) - 0.3) / 0.4);
    told.set(place, lock);
    put(own, place, way, lock);
    put(own, place, f, 0.12 + 0.5 * (1 - trust));
  }
  let now = Float64Array.from(own);
  for (let round = 0; round < 60; round += 1) {
    const next = Float64Array.from(own);
    for (const place of places) for (let k = 0; k < 6; k += 1) {
      let sum = 0;
      for (const other of near[place]) sum += now[other * 6 + k];
      next[place * 6 + k] = (own[place * 6 + k] * 0.6 + 1.6 * sum / near[place].length) / 2.2 * 1.35;
    }
    now = next;
  }
  // the strongest direction of each
  const way = new Float64Array(size * 3);
  for (const place of places) {
    const p = place * 6, n = [facing[place * 3], facing[place * 3 + 1], facing[place * 3 + 2]];
    let v = fall.get(place).map((value, axis) => value + 0.01 * (axis + 1));
    for (let turn = 0; turn < 24; turn += 1) {
      const [x, y, z] = v, w = [now[p] * x + now[p + 1] * y + now[p + 2] * z, now[p + 1] * x + now[p + 3] * y + now[p + 4] * z, now[p + 2] * x + now[p + 4] * y + now[p + 5] * z];
      const into = w[0] * n[0] + w[1] * n[1] + w[2] * n[2], u = [w[0] - n[0] * into, w[1] - n[1] * into, w[2] - n[2] * into], long = Math.hypot(...u);
      if (long < 1e-12) break;
      v = u.map(value => value / long);
    }
    way.set(v, place * 3);
  }
  // each the same way as its neighbours, from the surest place on; and then all of them down, if most are not
  const dot = (a, b) => way[a * 3] * way[b * 3] + way[a * 3 + 1] * way[b * 3 + 1] + way[a * 3 + 2] * way[b * 3 + 2];
  const with_ = place => { const f = fall.get(place); return way[place * 3] * f[0] + way[place * 3 + 1] * f[1] + way[place * 3 + 2] * f[2]; };
  const turn = place => { for (let axis = 0; axis < 3; axis += 1) way[place * 3 + axis] *= -1; };
  const start = places.reduce((best, place) => (Math.abs(with_(place)) * told.get(place) > Math.abs(with_(best)) * told.get(best) ? place : best), places[0]);
  const done = new Set(), waiting = queue();
  waiting.push(0, start);
  const from = new Map(), doubt = new Map();
  while (waiting.size) {
    const [, place] = waiting.pop();
    if (done.has(place)) continue;
    done.add(place);
    if (from.has(place) && dot(place, from.get(place)) < 0) turn(place);
    // where two neighbours go nearly across each other, nobody can say: those are the last
    for (const next of near[place]) if (!done.has(next)) { const unsure = 1 - Math.abs(dot(place, next)); if (unsure < (doubt.get(next) ?? 9)) { from.set(next, place); doubt.set(next, unsure); waiting.push(unsure, next); } }
  }
  if (places.reduce((sum, place) => sum + with_(place), 0) < 0) places.forEach(turn);
  return way;
}

/**
 * The piece with where each of its points is on its lock. `trust` is how much its form says which way the locks go: a
 * braid has a ridge across at each turn, and says it wrong.
 */
export function stranded(piece, { towards = null, trust = 1 } = {}) {
  const surface = surfaceOf(piece), { size, at, facing, near } = surface;
  const across = new Float64Array(size), length = new Float64Array(size), ways = new Float64Array(size * 3);
  const wanted = (a, b) => {
    const e = [0, 1, 2].map(axis => at[b * 3 + axis] - at[a * 3 + axis]);
    let over = 0, far = 0;
    for (const place of [a, b]) {
      const [nx, ny, nz] = [facing[place * 3], facing[place * 3 + 1], facing[place * 3 + 2]], [x, y, z] = [ways[place * 3], ways[place * 3 + 1], ways[place * 3 + 2]];
      over += (e[0] * (ny * z - nz * y) + e[1] * (nz * x - nx * z) + e[2] * (nx * y - ny * x)) / 2;
      far += (e[0] * x + e[1] * y + e[2] * z) / 2;
    }
    return [over, far, Math.hypot(...e)];
  };
  const bodies = bodiesIn(surface), largest = Math.max(...bodies.map(places => places.length));
  bodies.forEach((places, body) => {
    if (places.length < 4) return;
    // what was told is of the hair on the head: a braid or a bun that hangs from it has a form of its own
    const told = places.length === largest;
    const way = combed(surface, places, falling(surface, places, told ? towards : null), told ? trust : 1);
    for (const place of places) for (let axis = 0; axis < 3; axis += 1) ways[place * 3 + axis] = way[place * 3 + axis];
    // from the front, around both sides: where they meet, at the back, the threads need not match
    const front = places.reduce((best, place) => (at[place * 3 + 2] + 0.2 * at[place * 3 + 1] > at[best * 3 + 2] + 0.2 * at[best * 3 + 1] ? place : best), places[0]);
    const cost = new Map([[front, 0]]), done = new Set(), waiting = queue();
    waiting.push(0, front);
    while (waiting.size) {
      const [, place] = waiting.pop();
      if (done.has(place)) continue;
      done.add(place);
      for (const next of near[place]) {
        if (done.has(next)) continue;
        const [over, far, long] = wanted(place, next);
        // where the locks part, or come together at the crown, is the last place to go through
        const alike = ways[place * 3] * ways[next * 3] + ways[place * 3 + 1] * ways[next * 3 + 1] + ways[place * 3 + 2] * ways[next * 3 + 2];
        const total = cost.get(place) + long * (1 + 60 * (1 - alike));
        if (total < (cost.get(next) ?? Infinity)) { cost.set(next, total); across[next] = across[place] + over; length[next] = length[place] + far; waiting.push(total, next); }
      }
    }
    // then each finds its place among its neighbours; along a lock, `across` does not change
    const links = new Map(places.map(place => [place, [...near[place]].map(next => { const [over, far, long] = wanted(place, next); return { next, over, far, firm: 1 + 24 * (far / long) ** 2, met: Math.abs(across[next] - across[place] - over) > threads * 0.45 }; })]));
    for (let round = 0; round < 260; round += 1) for (const place of places) {
      let sum = 0, all = 0, reach = 0, count = 0;
      for (const { next, over, far, firm, met } of links.get(place)) { if (!met) { sum += firm * (across[next] - over); all += firm; } reach += length[next] - far; count += 1; }
      if (all) across[place] += 1.6 * (sum / all - across[place]);
      if (count) length[place] += 1.5 * (reach / count - length[place]);
    }
    // each lock begins somewhere else on the square
    const shift = (body * 0.618034 % 1) * threads, least = Math.min(...places.map(place => across[place])), short = Math.min(...places.map(place => length[place]));
    for (const place of places) { across[place] += shift - least; length[place] += shift * 3 - short; }
  });
  return laid(piece, surface, { across, length, ways, wanted, sure: sureness(surface, { across, ways, wanted }) });
}

/** How much the threads of each place are the threads of its neighbours. */
function sureness({ size, near }, { across, ways, wanted }) {
  let sure = new Float64Array(size).fill(1);
  for (let place = 0; place < size; place += 1) {
    for (const next of near[place]) {
      const [over, , long] = wanted(place, next), off = across[next] - across[place] - over, alike = [0, 1, 2].reduce((sum, axis) => sum + ways[place * 3 + axis] * ways[next * 3 + axis], 0);
      const torn = Math.abs(off - Math.round(off / threads) * threads) / (long || 1);
      sure[place] = Math.min(sure[place], (1 - eased((torn - 0.3) / 0.5)) * eased((alike - 0.25) / 0.5));
    }
  }
  for (let round = 0; round < 2; round += 1) sure = sure.map((value, place) => (near[place].length ? Math.min(value, 0.35 * value + 0.65 * near[place].reduce((sum, next) => sum + sure[next], 0) / near[place].length) : value));
  return sure;
}

/** Written on the vertices: where the two sides met, a vertex is two, one for each side, a whole number of squares apart. */
function laid(piece, { of }, { across, length, ways, wanted, sure }) {
  const index = Uint32Array.from(piece.index), copies = new Map(), from = [], over = [];
  const count = piece.position.length / 3;
  for (let vertex = 0; vertex < count; vertex += 1) { from.push(vertex); over.push(of[vertex] < 0 ? 0 : across[of[vertex]]); }
  for (let corner = 0; corner < index.length; corner += 3) {
    const first = of[index[corner]];
    for (const k of [1, 2]) {
      const vertex = index[corner + k], place = of[vertex];
      if (place < 0 || first < 0 || place === first) continue;
      const turns = Math.round((across[first] + wanted(first, place)[0] - across[place]) / threads);
      if (!turns) continue;
      const key = `${vertex} ${turns}`;
      if (!copies.has(key)) { copies.set(key, from.length); from.push(vertex); over.push(across[place] + turns * threads); }
      index[corner + k] = copies.get(key);
    }
  }
  const least = Math.min(0, ...over), back = Math.ceil(-least / threads) * threads;
  const strand = { across: Float32Array.from(over, value => value + back), along: Float32Array.from(from, vertex => (of[vertex] < 0 ? 0 : length[of[vertex]])), way: Float32Array.from(from.flatMap(vertex => (of[vertex] < 0 ? [1, 0, 0] : [...ways.subarray(of[vertex] * 3, of[vertex] * 3 + 3)]))), sure: Float32Array.from(from, vertex => (of[vertex] < 0 ? 0 : sure[of[vertex]])) };
  const taken = (list, wide) => { const all = new list.constructor(from.length * wide); from.forEach((vertex, at) => { for (let k = 0; k < wide; k += 1) all[at * wide + k] = list[vertex * wide + k]; }); return all; };
  return {
    position: taken(piece.position, 3), normal: taken(piece.normal, 3), paint: taken(piece.paint, 4), finish: taken(piece.finish, 4), tint: taken(piece.tint, 4), grip: taken(piece.grip, 4),
    ...(piece.joint && { joint: taken(piece.joint, 4), weight: taken(piece.weight, 4) }), index, strand,
  };
}
