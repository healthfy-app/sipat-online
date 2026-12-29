/**
 * The clothes, ironed. The source shrank them onto the body, and that left lumps on the large cloths and hems that show
 * every one of them. Here each cloth is made smooth, what is sewn on it (a pocket, a stripe, a button) goes where the
 * cloth goes, and each hem is made again as an even ring. Nothing is added to what a person wears.
 *
 * The hands and the bare arms of the source are left out: the ones of hands.mjs are the same with any clothes.
 */
import { hemsFor, joined, remade } from './hems.mjs';
import { surfaceOf } from './mesh.mjs';
import { bodiesOf, cornerOf, cross, dot, minus, unit } from './surface.mjs';

const axes = [0, 1, 2];

function measured(piece, triangles) {
  const vertices = [...new Set(triangles.flat())], places = vertices.map(vertex => cornerOf(piece, vertex));
  const low = axes.map(axis => Math.min(...places.map(place => place[axis]))), high = axes.map(axis => Math.max(...places.map(place => place[axis])));
  return { triangles, vertices, low, high, size: axes.map(axis => high[axis] - low[axis]), middle: axes.map(axis => (high[axis] + low[axis]) / 2), paint: piece.paint[vertices[0] * 4] };
}

/** What a body is: a hand (or a bare arm), a cloth (or a leg), the hem of one (and what it goes around: 0 an arm, 1 a leg or the waist), or something sewn on. */
function kindOf({ triangles: { length: many }, size, high, middle, paint }, { skin, stripe }) {
  if (paint === skin && Math.abs(middle[0]) > 0.35) return 'hand';
  if (many > 300 && many < 1100 && paint !== stripe && paint !== skin) {
    if (size[0] < 0.08 && Math.abs(middle[0]) > 0.45) return 0;
    if (size[1] < 0.08 && size[0] > 0.2 && size[2] > 0.2 && middle[1] > 0.1 && middle[1] < 0.75) return 1;
  }
  const wide = Math.max(...size) > 0.58 && many > 1400, tube = (paint === skin && many > 800) || (high[1] < 0.45 && many > 880);
  return wide || tube ? 'cloth' : 'sewn';
}

/** What has to stay a line: an open edge, a sharp one, and where a colour ends and another begins. Of each place on one, the next ones along it. */
function linesOf(piece, triangles, { of, at }) {
  const edges = new Map(), lines = new Map();
  for (const corners of triangles) {
    const places = corners.map(corner => of[corner]);
    if (new Set(places).size < 3) continue;
    const [a, b, c] = places.map(place => at.subarray(place * 3, place * 3 + 3)), face = { facing: unit(cross(minus(b, a), minus(c, a))), paint: piece.paint[corners[0] * 4] };
    places.forEach((place, k) => { const next = places[(k + 1) % 3], key = `${Math.min(place, next)},${Math.max(place, next)}`; edges.set(key, [...(edges.get(key) ?? []), face]); });
  }
  for (const [key, [one, other]] of edges) {
    if (other && one.paint === other.paint && dot(one.facing, other.facing) > 0.5) continue;
    const [a, b] = key.split(',').map(Number);
    lines.set(a, [...(lines.get(a) ?? []), b]).set(b, [...(lines.get(b) ?? []), a]);
  }
  return lines;
}

/**
 * The same surface without its lumps: each round, every place goes toward the ones beside it and then back out, so that
 * the whole does not shrink. The lines go first, each only along itself, and then the cloth between them.
 */
function ironed({ size, at, near }, lines, held, rounds) {
  let now = Float64Array.from(at);
  const smooth = (beside, times) => {
    for (let round = 0; round < times * 2; round += 1) {
      const much = round % 2 ? -0.52 : 0.5, next = Float64Array.from(now);
      for (const [place, others] of beside) {
        if (others.length < 2 || held.has(place)) continue;
        for (const axis of axes) { let sum = 0; for (const other of others) sum += now[other * 3 + axis]; next[place * 3 + axis] += much * (sum / others.length - now[place * 3 + axis]); }
      }
      now = next;
    }
  };
  const onLine = place => (lines.get(place)?.length ?? 0) > 1;
  smooth([...lines], 3 * rounds);
  smooth(Array.from({ length: size }, (_, place) => [place, near[place]]).filter(([place]) => !onLine(place)), rounds);
  return now;
}

/** How far the cloths went from any point: as much as the nearest of them did. */
function movedAt(steps) {
  const cell = 0.04, cells = new Map(), keyOf = place => place.map(value => Math.floor(value / cell));
  for (const step of steps) { const key = keyOf(step.from).join(); cells.set(key, [...(cells.get(key) ?? []), step]); }
  return place => {
    const [i, j, k] = keyOf(place);
    let total = 0;
    const by = [0, 0, 0];
    for (let x = i - 1; x <= i + 1; x += 1) for (let y = j - 1; y <= j + 1; y += 1) for (let z = k - 1; z <= k + 1; z += 1) for (const { from, step } of cells.get(`${x},${y},${z}`) ?? []) {
      const much = Math.exp(-((from[0] - place[0]) ** 2 + (from[1] - place[1]) ** 2 + (from[2] - place[2]) ** 2) / (2 * 0.013 ** 2));
      total += much;
      for (const axis of axes) by[axis] += much * step[axis];
    }
    return total > 1e-4 ? by.map(value => value / total) : [0, 0, 0];
  };
}

/** `paints` says which numbers of the source are skin and the stripes that shine. */
export function ironedClothes(piece, paints, rounds = 9) {
  const position = Float32Array.from(piece.position), normal = Float32Array.from(piece.normal);
  const bodies = bodiesOf(piece).map(triangles => { const body = measured(piece, triangles); return { ...body, kind: kindOf(body, paints) }; });
  const steps = [], hems = [], tucked = new Map();
  for (const body of bodies.filter(({ kind }) => kind === 'cloth')) {
    const { triangles, vertices, paint } = body, own = { ...piece, index: Uint32Array.from(triangles.flat()) }, surface = surfaceOf(own), hem = paint === paints.skin ? null : hemsFor(piece, body);
    const places = ironed(surface, linesOf(piece, triangles, surface), new Set([...hem?.held ?? []].map(vertex => surface.of[vertex])), rounds);
    // what is sewn on it goes in and out with it, and not along it: there only the places of the cloth moved
    for (let place = 0; place < surface.size; place += 1) {
      const [from, to, facing] = [surface.at, places, surface.facing].map(list => [...list.subarray(place * 3, place * 3 + 3)]), out = dot(minus(to, from), facing);
      steps.push({ from, step: facing.map(value => value * out) });
    }
    for (const vertex of vertices) position.set(places.subarray(surface.of[vertex] * 3, surface.of[vertex] * 3 + 3), vertex * 3);
    if (hem) hems.push(...hem.finish(position, tucked));
    // it faces another way now; the two sides of a sharp edge stay two
    const sharp = surfaceOf(own, { apart: true }), facing = new Float64Array(sharp.size * 3), moved = { position };
    for (const corners of triangles) {
      const [a, b, c] = corners.map(corner => cornerOf(moved, corner)), across = cross(minus(b, a), minus(c, a));
      for (const corner of corners) for (const axis of axes) facing[sharp.of[corner] * 3 + axis] += across[axis];
    }
    for (const vertex of vertices) normal.set(tucked.get(vertex) ?? unit([...facing.subarray(sharp.of[vertex] * 3, sharp.of[vertex] * 3 + 3)]), vertex * 3);
  }
  const moved = movedAt(steps);
  for (const { vertices, size } of bodies.filter(({ kind }) => kind === 'sewn')) {
    const each = vertices.map(vertex => moved(cornerOf(piece, vertex)));
    // a button or a badge is stiff: it moves as one
    const stiff = Math.max(...size) < 0.15 && axes.map(axis => each.reduce((sum, by) => sum + by[axis], 0) / each.length);
    vertices.forEach((vertex, at) => { for (const axis of axes) position[vertex * 3 + axis] += (stiff || each[at])[axis]; });
  }
  const kept = bodies.filter(({ kind }) => kind === 'cloth' || kind === 'sewn').flatMap(({ triangles }) => triangles).flat();
  hems.push(...bodies.filter(({ kind }) => typeof kind === 'number').map(body => remade(piece, body, body.kind)));
  return joined({ ...piece, position, normal, index: Uint32Array.from(kept), tucked }, hems);
}
