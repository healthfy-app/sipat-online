/**
 * The hems of the clothes: even rings, all made the same way. The ones the source has are made again as far out as they
 * were on each side; a cloth that is cut straight where it ends, in plain sight, gets a narrow one of its own colour.
 */
import { cornerOf, cross, dot, minus, touch, unit } from './surface.mjs';

const axes = [0, 1, 2];
const blunt = value => Math.sign(value) * Math.abs(value) ** 0.62;

/** Values around a ring, made even; an open one keeps its two ends. */
function even(values, rounds, open) {
  const count = values.length;
  let now = values;
  for (let round = 0; round < rounds; round += 1) now = now.map((value, at) => (open && (at === 0 || at === count - 1) ? value : (now[(at + count - 1) % count] + 2 * value + now[(at + 1) % count]) / 4));
  return now;
}

/**
 * A round band along a path around the piece. `path` says at each step the angle, how far out it is and where it is
 * along the axis; each vertex is painted and pulled as the nearest one of those it was made from.
 */
function bandAlong(piece, vertices, { path, open, axis, middle, thick, tall, sides = 8 }) {
  const [u, v] = axis ? [0, 2] : [1, 2], places = vertices.map(vertex => cornerOf(piece, vertex));
  // an open band is closed at its two ends
  const steps = open ? [{ ...path[0], thin: 0.05 }, ...path, { ...path.at(-1), thin: 0.05 }] : path, count = steps.length * sides;
  const band = { position: new Float32Array(count * 3), normal: new Float32Array(count * 3), index: [], from: new Uint32Array(count) };
  steps.forEach(({ angle, far, high, thin = 1 }, step) => {
    for (let side = 0; side < sides; side += 1) {
      const lean = (side + 0.5) / sides * 2 * Math.PI, vertex = step * sides + side, out = far + blunt(Math.cos(lean)) * thick * thin, place = [0, 0, 0], facing = [0, 0, 0];
      place[axis] = high + blunt(Math.sin(lean)) * tall * thin;
      place[u] = middle[u] + Math.cos(angle) * out;
      place[v] = middle[v] + Math.sin(angle) * out;
      facing[axis] = Math.sin(lean) * 0.7;
      facing[u] = Math.cos(angle) * Math.cos(lean);
      facing[v] = Math.sin(angle) * Math.cos(lean);
      band.position.set(place, vertex * 3);
      band.normal.set(unit(facing), vertex * 3);
      let nearest = 9;
      places.forEach((other, at) => { const apart = Math.hypot(...minus(other, place)); if (apart < nearest) { nearest = apart; band.from[vertex] = vertices[at]; } });
      if (open && step === steps.length - 1) continue;
      const beside = step * sides + (side + 1) % sides, next = (step + 1) % steps.length * sides + side, across = (step + 1) % steps.length * sides + (side + 1) % sides;
      band.index.push(vertex, beside, next, beside, across, next);
    }
  });
  // around an arm the corners are counted the other way than around a leg
  const at = open ? sides * 6 : 0, [a, b, c] = band.index.slice(at, at + 3).map(vertex => cornerOf(band, vertex));
  if (dot(cross(minus(b, a), minus(c, a)), band.normal.subarray(band.index[at] * 3, band.index[at] * 3 + 3)) < 0) for (let k = 0; k < band.index.length; k += 3) [band.index[k + 1], band.index[k + 2]] = [band.index[k + 2], band.index[k + 1]];
  return band;
}

const around = (place, middle, [u, v], count) => ({ bin: Math.floor((Math.atan2(place[v] - middle[v], place[u] - middle[u]) / (2 * Math.PI) + 1) * count) % count, out: Math.hypot(place[u] - middle[u], place[v] - middle[v]) });

/** A hem the source has, made again. `axis` is what it goes around: 0 an arm, 1 a leg or the waist. */
export function remade(piece, { vertices, low, high, size, middle }, axis) {
  const [u, v] = axis ? [0, 2] : [1, 2], wide = Math.max(size[u], size[v]) > 0.4, count = wide ? 56 : 30, thick = wide ? 0.013 : 0.012;
  const far = Array.from({ length: count }, () => 0);
  for (const vertex of vertices) {
    const { bin, out } = around(cornerOf(piece, vertex), middle, [u, v], count);
    for (const by of [-1, 0, 1]) { const beside = (bin + by + count) % count; far[beside] = Math.max(far[beside], out); }
  }
  const path = even(far, 6).map((value, at) => ({ angle: (at + 0.5) / count * 2 * Math.PI, far: value - thick * 0.75, high: middle[axis] }));
  return bandAlong(piece, vertices, { path, axis, middle, thick, tall: (high[axis] - low[axis]) / 2 * 0.94 });
}

/** Where a cloth ends, by the way out: down (its bottom, or each of its two legs), up (a sock) and along each arm. */
function endsOf(piece, { vertices, low, high, size }) {
  const ends = [], places = vertices.map(vertex => ({ vertex, at: cornerOf(piece, vertex) }));
  const bottom = places.filter(({ at }) => at[1] < low[1] + 0.02);
  if (size[0] > 0.5) {
    const legs = !bottom.some(({ at }) => Math.abs(at[0]) < 0.04);
    for (const side of legs ? [-1, 1] : [0]) ends.push({ axis: 1, way: -1, edge: low[1], near: bottom.filter(({ at }) => !side || at[0] * side > 0) });
  }
  // a sock ends at its top
  if (size[0] < 0.3 && high[1] < 0.45) ends.push({ axis: 1, way: 1, edge: high[1], near: places.filter(({ at }) => at[1] > high[1] - 0.012) });
  if (high[0] > 0.33 && high[1] > 1) for (const side of [-1, 1]) {
    const edge = side < 0 ? low[0] : high[0];
    ends.push({ axis: 0, way: side, edge, near: places.filter(({ at }) => at[1] > 0.95 && (edge - at[0]) * side < 0.02) });
  }
  return ends.filter(({ near }) => near.length > 12).map(end => ({ ...end, middle: axes.map(axis => { const values = end.near.map(({ at }) => at[axis]); return (Math.min(...values) + Math.max(...values)) / 2; }) }));
}

/** Whether that end is in sight: from most sides, it is the first thing one meets. */
function inSight(piece, { triangles }, { axis, way, edge, middle }) {
  const own = new Set(triangles.flat()), [u, v] = axis ? [0, 2] : [1, 2];
  let seen = 0;
  for (let at = 0; at < 12; at += 1) {
    const out = [0, 0, 0], from = [...middle];
    out[u] = Math.cos(at / 12 * 2 * Math.PI);
    out[v] = Math.sin(at / 12 * 2 * Math.PI);
    from[axis] = edge - way * 0.012;
    const met = touch(piece, from.map((value, k) => value + out[k]), out.map(value => -value));
    if (met && own.has(piece.index[met.at])) seen += 1;
  }
  return seen >= 6;
}

/**
 * The hem of a cloth that has none. The places of the cloth that end there go inside it: `position` is where they are
 * now, and is changed; which way each of them faces is added to `tucked`.
 */
function added(piece, position, tucked, { axis, way, middle, near }) {
  const [u, v] = axis ? [0, 2] : [1, 2], count = axis && near.length > 60 ? 88 : 30, thick = 0.0105, tall = 0.0115;
  const far = Array.from({ length: count }, () => 0), edge = Array.from({ length: count }, () => null);
  for (const { at } of near) {
    const { bin, out } = around(at, middle, [u, v], count);
    far[bin] = Math.max(far[bin], out);
    edge[bin] = edge[bin] === null ? at[axis] : Math.max(edge[bin] * way, at[axis] * way) * way;
  }
  // a side without places is where a coat is open, if it is more than a step or two
  const known = edge.map(value => value !== null), gapAt = known.findIndex((_, at) => [0, 1, 2, 3].every(by => !known[(at + by) % count])), open = gapAt >= 0;
  let bins = Array.from({ length: count }, (_, at) => (open ? gapAt + at : at) % count);
  if (open) { while (!known[bins[0]]) bins.shift(); while (!known[bins.at(-1)]) bins.pop(); }
  bins = bins.map((bin, step, all) => {
    if (known[bin]) return { bin, far: far[bin], edge: edge[bin] };
    const other = [1, 2, 3, 4].flatMap(by => [all[(step + by) % all.length], all[(step - by + all.length) % all.length]]).find(one => known[one]);
    return { bin, far: far[other], edge: edge[other] };
  });
  const fars = even(bins.map(bin => bin.far), 5, open), edges = even(bins.map(bin => bin.edge), 5, open);
  const path = bins.map(({ bin }, step) => ({ bin, angle: (bin + 0.5) / count * 2 * Math.PI, far: fars[step] - thick * 0.55, high: edges[step] - way * tall * 0.8 }));
  const at = new Map(path.map(step => [step.bin, step]));
  for (const { vertex } of near) {
    const place = [...position.subarray(vertex * 3, vertex * 3 + 3)], { bin, out } = around(place, middle, [u, v], count), step = at.get(bin);
    if (!step || (place[axis] - step.high) * way < -tall * 0.6) continue;
    const scale = Math.min(1, step.far / (out || 1));
    place[u] = middle[u] + (place[u] - middle[u]) * scale;
    place[v] = middle[v] + (place[v] - middle[v]) * scale;
    place[axis] = step.high;
    position.set(place, vertex * 3);
    // there it faces out, as the cloth above it: the cut it had there faced down, and would darken that
    const facing = [0, 0, 0], lined = [u, v].reduce((sum, axisOf) => sum + piece.normal[vertex * 3 + axisOf] * (place[axisOf] - middle[axisOf]), 0) < -0.3 * (out || 1);
    for (const axisOf of [u, v]) facing[axisOf] = (place[axisOf] - middle[axisOf]) / (out * scale || 1) * (lined ? -1 : 1);
    tucked.set(vertex, facing);
  }
  return bandAlong(piece, near.map(({ vertex }) => vertex), { path, open, axis, middle, thick, tall });
}

/** The hems of the ends in sight of this cloth; `finish` tucks the cloth into them, wherever it is by then. */
export function hemsFor(piece, body) {
  const ends = endsOf(piece, body).filter(end => inSight(piece, body, end));
  return { held: new Set(ends.flatMap(({ near, edge, axis }) => near.filter(({ at }) => Math.abs(at[axis] - edge) < 0.006).map(({ vertex }) => vertex))), finish: (position, tucked) => ends.map(end => added(piece, position, tucked, end)) };
}

/** The piece and these bands, each vertex painted and pulled as the one it was made from. */
export function joined(piece, bands) {
  const all = { ...piece }, count = piece.position.length / 3;
  const put = (group, parts) => { const whole = new piece[group].constructor(piece[group].length + parts.reduce((sum, part) => sum + part.length, 0)); whole.set(piece[group]); let at = piece[group].length; for (const part of parts) { whole.set(part, at); at += part.length; } all[group] = whole; };
  put('position', bands.map(band => band.position));
  put('normal', bands.map(band => band.normal));
  for (const group of ['paint', 'finish', 'tint', 'grip', 'joint', 'weight']) put(group, bands.map(band => band[group] ?? [...band.from].flatMap(vertex => (group === 'paint' ? [piece.paint[vertex * 4], piece.paint[vertex * 4], 124, 0] : [...piece[group].subarray(vertex * 4, vertex * 4 + 4)]))));
  let start = count;
  const index = [...piece.index];
  for (const band of bands) { for (const vertex of band.index) index.push(start + vertex); start += band.position.length / 3; }
  all.index = Uint32Array.from(index);
  return all;
}
