/**
 * Where a lock of hair begins. The source cuts some of them straight across, and the cut stands out of the hair. Here the
 * beginning of each lies inside the hair it comes out of, and from there on it goes as the source has it.
 */
import { along, bodiesOf, cornerOf, cross, dot, minus, unit } from './surface.mjs';

/** the middle of the head, which every direction on it is measured from */
const middle = [0, 1.72, 0];
/** how much of a lock is bent to get there, how deep under the surface of the hair it starts, and how far in from its edge */
const bent = 0.12, deep = 0.024, inside = 0.035;
/** how much around a point the surface of the hair is taken from: less, and each of its folds would show on the lock */
const around = 0.014;
/** a lock follows the shape of the face down to the chin, and not at all from the shoulders on */
const chin = 1.45, shoulders = 1.15;

const eased = at => { const t = Math.max(0, Math.min(1, at)); return t * t * (3 - 2 * t); };
const far = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);

/** The piece following the shape of the head from `high` up, less and less below it, and from `low` down no more than it did. */
export function following(piece, low, high, vertices = new Set(piece.index)) {
  const finish = Uint8Array.from(piece.finish);
  for (const vertex of vertices) finish[vertex * 4 + 2] = Math.max(finish[vertex * 4 + 2], Math.round(255 * eased((piece.position[vertex * 3 + 1] - low) / (high - low))));
  return { ...piece, finish };
}

/** A body with each of its points once, however many vertices are there, and what each of them is joined to. */
function jointed(piece, triangles) {
  const places = new Map(), points = [];
  const pointOf = vertex => {
    const at = cornerOf(piece, vertex), key = at.map(value => Math.round(value * 1e5)).join();
    if (!places.has(key)) { places.set(key, points.length); points.push({ at, vertices: new Set(), near: new Set() }); }
    const point = places.get(key);
    points[point].vertices.add(vertex);
    return point;
  };
  const faces = triangles.map(triangle => triangle.map(pointOf)).filter(([a, b, c]) => a !== b && b !== c && c !== a);
  for (const face of faces) face.forEach((point, k) => { points[point].near.add(face[(k + 1) % 3]).add(face[(k + 2) % 3]); });
  return { points, faces };
}

const facingOf = (points, [a, b, c]) => cross(minus(points[b].at, points[a].at), minus(points[c].at, points[a].at));

/** The points of the face a lock was cut at: the largest one that is flat, with a sharp edge all around; null when there is none. */
function cutOf({ points, faces }) {
  const across = faces.map(face => facingOf(points, face)), facings = across.map(unit);
  const beside = new Map();
  faces.forEach((face, at) => face.forEach((point, k) => {
    const edge = [point, face[(k + 1) % 3]].sort((a, b) => a - b).join();
    beside.set(edge, [...(beside.get(edge) ?? []), at]);
  }));
  const neighbours = faces.map(() => []);
  for (const pair of beside.values()) if (pair.length === 2) { neighbours[pair[0]].push(pair[1]); neighbours[pair[1]].push(pair[0]); }
  const seen = new Set();
  let cut = null;
  faces.forEach((_, first) => {
    if (seen.has(first)) return;
    const flat = [first], edges = [];
    seen.add(first);
    for (const face of flat) for (const next of neighbours[face]) {
      const level = dot(facings[first], facings[next]);
      if (level > 0.998) { if (!seen.has(next)) { seen.add(next); flat.push(next); } } else edges.push(level);
    }
    const size = flat.reduce((sum, face) => sum + Math.hypot(...across[face]) / 2, 0);
    const corners = new Set(flat.flatMap(face => faces[face]));
    const sharp = edges.length > 0 && edges.reduce((sum, level) => sum + level, 0) / edges.length < 0.7;
    if (corners.size >= 7 && sharp && size > (cut?.size ?? 0.0006)) cut = { size, corners };
  });
  return cut?.corners ?? null;
}

/** How far each point is from where the lock was cut, along the lock; only as far as it is bent. */
function alongLock({ points }, cut) {
  const lengths = new Map([...cut].map(point => [point, 0]));
  const waiting = [...cut];
  while (waiting.length) {
    waiting.sort((a, b) => lengths.get(b) - lengths.get(a));
    const point = waiting.pop();
    for (const next of points[point].near) {
      const length = lengths.get(point) + far(points[point].at, points[next].at);
      if (length < bent && length < (lengths.get(next) ?? Infinity)) { if (!lengths.has(next)) waiting.push(next); lengths.set(next, length); }
    }
  }
  return lengths;
}

/** The surface of the hair the locks come out of, without its edge: for any point, the nearest place under it. */
function beneath(piece, hair) {
  const { points } = hair;
  const surface = points.map(({ at, vertices }) => {
    const [vertex] = vertices, facing = [0, 1, 2].map(axis => piece.normal[vertex * 3 + axis]);
    return { at, facing, out: dot(facing, unit(minus(at, middle))) > 0.3 };
  });
  const edge = surface.filter(place => !place.out);
  const places = surface.filter(place => place.out && edge.every(other => far(other.at, place.at) > inside));
  return from => {
    const apart = places.map(place => far(place.at, from)), nearest = Math.min(...apart);
    let total = 0, at = [0, 0, 0], facing = [0, 0, 0];
    places.forEach((place, k) => {
      const much = Math.exp((nearest ** 2 - apart[k] ** 2) / (2 * around ** 2));
      if (much < 1e-3) return;
      total += much;
      at = along(at, place.at, much);
      facing = along(facing, place.facing, much);
    });
    return along(at.map(value => value / total), unit(facing), -deep);
  };
}

/**
 * The hair with every lock that was cut straight across starting inside it; the largest body is what the others come out of.
 * Locks that are all one body have no single face where they were cut: for them, it is all that is `above` a height.
 */
export function rooted(piece, above) {
  const position = Float32Array.from(piece.position), normal = Float32Array.from(piece.normal), hanging = new Set();
  const [hair, ...others] = bodiesOf(piece).map(triangles => jointed(piece, triangles)).sort((a, b) => b.points.length - a.points.length);
  const under = beneath(piece, hair), paintOf = ({ points: [{ vertices }] }) => piece.paint[[...vertices][0] * 4];
  for (const lock of others) {
    const cut = above ? new Set(lock.points.flatMap(({ at }, k) => (at[1] > above ? [k] : []))) : cutOf(lock);
    if (!cut?.size || paintOf(lock) !== paintOf(hair)) continue;
    const moved = alongLock(lock, cut);
    const points = lock.points.map((point, k) => {
      if (!moved.has(k)) return point;
      const much = 1 - eased(moved.get(k) / bent);
      return { ...point, at: along(point.at, minus(under(point.at), point.at), much) };
    });
    // it faces another way where it was bent
    const facings = points.map(() => [0, 0, 0]);
    for (const face of lock.faces) { const facing = facingOf(points, face); for (const point of face) facings[point] = along(facings[point], facing, 1); }
    points.forEach(({ at, vertices, near }, k) => {
      const turned = moved.has(k) || [...near].some(next => moved.has(next));
      for (const vertex of vertices) {
        if (moved.has(k)) position.set(at, vertex * 3);
        if (turned) normal.set(unit(facings[k]), vertex * 3);
        hanging.add(vertex);
      }
    });
  }
  return following({ ...piece, position, normal }, shoulders, chin, hanging);
}
