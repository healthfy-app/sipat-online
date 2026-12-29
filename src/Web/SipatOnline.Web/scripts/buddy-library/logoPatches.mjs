/**
 * The company's logo: a patch of its own on the hard hat, on the badge, on the chest and, large, on the back.
 *
 * No file carries a logo: the screen draws each company's own, on a patch that only says where it goes. A patch is a few
 * triangles lying just above the surface, pulled by the same bones as what is under them. Where a vertex of the rest
 * keeps the second colour of a hair, one of a patch keeps its place on the picture, two bytes across and two down.
 */
import { along, bodiesOf, cornerOf, cross, dot, minus, pullAt, touch, unit, without } from './surface.mjs';

/** how far above the surface a patch lies */
const lift = 0.004;

/** The bones of each point, mostly those of the whole patch. */
function stiffer(pulls, much = 0.7) {
  const all = new Map(), total = pulls.reduce((sum, { weight }) => sum + weight.reduce((a, b) => a + b, 0), 0);
  for (const { joint, weight } of pulls) joint.forEach((bone, slot) => { if (weight[slot]) all.set(bone, (all.get(bone) ?? 0) + weight[slot] / total); });
  return pulls.map(({ joint, weight }) => {
    const own = new Map([...all].map(([bone, share]) => [bone, share * much])), sum = weight.reduce((a, b) => a + b, 0) || 1;
    joint.forEach((bone, slot) => { if (weight[slot]) own.set(bone, (own.get(bone) ?? 0) + weight[slot] / sum * (1 - much)); });
    const strongest = [...own].sort((a, b) => b[1] - a[1]).slice(0, 4);
    return { joint: [0, 1, 2, 3].map(slot => strongest[slot]?.[0] ?? 0), weight: [0, 1, 2, 3].map(slot => strongest[slot]?.[1] ?? 0) };
  });
}

function patchOf({ points, facings, places, corners, index }, piece) {
  const count = points.length;
  const place = value => { const whole = Math.round(Math.max(0, Math.min(1, value)) * 65535); return [whole >> 8, whole & 255]; };
  const patch = {
    position: Float32Array.from(points.flatMap((point, at) => along(point, facings[at], lift))),
    normal: Float32Array.from(facings.flat()),
    // it is printed on what is under it, and shows its threads
    paint: Uint8Array.from(corners.flatMap(([corner]) => [...piece.paint.subarray(corner[0] * 4, corner[0] * 4 + 2), 128, piece.paint[corner[0] * 4 + 3]])),
    // it bends with what is under it
    finish: Uint8Array.from(corners.flatMap(([corner]) => [...piece.finish.subarray(corner[0] * 4, corner[0] * 4 + 4)])),
    tint: Uint8Array.from(places.flatMap(([across, down]) => [...place(across), ...place(down)])),
    grip: new Uint8Array(count * 4),
    index: Uint32Array.from(index),
  };
  if (piece.joint) {
    // a print is stiffer than the cloth: the bones of its middle pull all of it, or the logo would come out wavy when an arm goes up
    const pulls = stiffer(corners.map(([corner, share]) => pullAt(piece, corner, share)));
    patch.joint = Uint8Array.from(pulls.flatMap(pull => pull.joint));
    patch.weight = Float32Array.from(pulls.flatMap(pull => pull.weight));
  }
  return patch;
}

/** The points of a grid as a stretched cloth would lie on them: over what is sewn there, and not down into what is between. */
function taut(points, columns, out) {
  const wide = columns + 1, tall = points.length / wide, under = points.map(point => dot(point, out));
  let high = under;
  for (let round = 0; round < 60; round += 1) high = high.map((value, place) => {
    const column = place % wide, row = Math.floor(place / wide), across = column > 0 && column < columns, down = row > 0 && row < tall - 1;
    // an edge follows what it lies on, and is not pulled up by the middle
    const beside = [...(across && (down || row === 0 || row === tall - 1) ? [place - 1, place + 1] : []), ...(down && (across || column === 0 || column === columns) ? [place - wide, place + wide] : [])];
    return beside.length ? Math.max(under[place], beside.reduce((sum, other) => sum + high[other], 0) / beside.length) : value;
  });
  return points.map((point, place) => along(point, out, high[place] - under[place]));
}

/** The number that each of these takes for their sum to be as near as it can to the values: the least squares, solved by elimination. */
function fitted(rows, values) {
  const size = rows[0].length, table = Array.from({ length: size }, (_, i) => [...Array.from({ length: size }, (_, j) => rows.reduce((sum, row) => sum + row[i] * row[j], 0)), rows.reduce((sum, row, at) => sum + row[i] * values[at], 0)]);
  for (let i = 0; i < size; i += 1) {
    const best = table.slice(i).reduce((most, row, at) => (Math.abs(row[i]) > Math.abs(table[most][i]) ? i + at : most), i);
    [table[i], table[best]] = [table[best], table[i]];
    for (let row = 0; row < size; row += 1) if (row !== i) { const much = table[row][i] / table[i][i]; table[row] = table[row].map((value, at) => value - much * table[i][at]); }
  }
  return table.map((row, i) => row[size] / row[i]);
}

/**
 * The same points on one even curve, as a label that is stiffer than the cloth: laid on every fold, its edges would come
 * out wavy and the logo with them. It stands just clear of the highest of what is under it.
 */
function even(points, places, out) {
  const rows = places.map(([across, down]) => { const u = across - 0.5, v = down - 0.5; return [1, u, v, u * u, u * v, v * v, u * u * u, u * u * v, u * v * v, v * v * v]; });
  const under = points.map(point => dot(point, out)), curve = fitted(rows, under), on = rows.map(row => row.reduce((sum, value, at) => sum + value * curve[at], 0));
  const clear = Math.max(...under.map((value, at) => value - on[at]));
  return points.map((point, at) => along(point, out, on[at] + clear - under[at]));
}

/**
 * A grid dropped on a piece in a straight line, so that seen from there the logo is not bent, however the surface curves
 * under it. `towards` is where it is dropped to; left out, it is dropped straight at the surface under its middle.
 */
export function dropPatch(piece, { middle, towards, wide, tall }) {
  const straight = towards ?? (() => {
    const under = touch(piece, along(middle, [0, 0, 1], 1), [0, 0, -1]);
    const [a, b, c] = [0, 1, 2].map(k => cornerOf(piece, piece.index[under.at + k]));
    return unit(cross(minus(c, a), minus(b, a)));
  })();
  const facing = minus([0, 0, 0], straight), across = unit(cross([0, 1, 0], facing)), up = cross(facing, across);
  const columns = Math.max(10, Math.min(18, Math.round(wide / 0.02))), rows = Math.max(6, Math.min(14, Math.round(tall / 0.02)));
  let points = [];
  const corners = [], places = [];
  for (let row = 0; row <= rows; row += 1) for (let column = 0; column <= columns; column += 1) {
    const over = along(along(along(middle, across, (column / columns - 0.5) * wide), up, (row / rows - 0.5) * tall), facing, 1);
    const there = touch(piece, over, straight);
    if (!there) throw new Error('a patch falls off what it is laid on');
    points.push(there.point);
    corners.push([[0, 1, 2].map(k => piece.index[there.at + k]), there.share]);
    places.push([column / columns, 1 - row / rows]);
  }
  points = even(taut(points, columns, facing), places, facing);
  const at = (column, row) => points[Math.max(0, Math.min(rows, row)) * (columns + 1) + Math.max(0, Math.min(columns, column))];
  // which way it faces at each point comes from the points around it: smooth, whatever the facets under it
  const facings = points.map((_, place) => {
    const column = place % (columns + 1), row = Math.floor(place / (columns + 1));
    return unit(cross(minus(at(column + 1, row), at(column - 1, row)), minus(at(column, row + 1), at(column, row - 1))));
  });
  const index = [];
  for (let row = 0; row < rows; row += 1) for (let column = 0; column < columns; column += 1) {
    const corner = row * (columns + 1) + column;
    index.push(corner, corner + 1, corner + columns + 2, corner, corner + columns + 2, corner + columns + 1);
  }
  return { patch: patchOf({ points, facings, places, corners, index }, piece), aspect: wide / tall };
}

/** The badge, with its card left clean: the logo goes on it, a little in from its edges, in place of what was drawn there. */
export function cleanBadge(piece, isCard) {
  const card = [...new Set(piece.index)].filter(isCard);
  const mean = [0, 1, 2].map(axis => card.reduce((sum, vertex) => sum + piece.position[vertex * 3 + axis], 0) / card.length);
  // the triangles that face away from the body are the front of the card
  const outward = unit([mean[0], 0, mean[2]]);
  let facing = [0, 0, 0];
  const front = new Set();
  for (let at = 0; at < piece.index.length; at += 3) {
    const corners = [piece.index[at], piece.index[at + 1], piece.index[at + 2]];
    if (!corners.every(isCard)) continue;
    const first = cornerOf(piece, corners[0]);
    const lying = cross(minus(cornerOf(piece, corners[1]), first), minus(cornerOf(piece, corners[2]), first));
    if (dot(unit(lying), outward) < 0.7) continue;
    facing = along(facing, lying, 1);
    corners.forEach(corner => front.add(corner));
  }
  facing = unit(facing);
  const up = unit(along([0, 1, 0], facing, -facing[1])), across = cross(up, facing);
  const seen = vertex => { const from = minus(cornerOf(piece, vertex), mean); return [dot(from, across), dot(from, up), dot(from, facing)]; };
  const places = [...front].map(seen);
  const [left, low] = [0, 1].map(axis => Math.min(...places.map(place => place[axis])));
  const [right, high, out] = [0, 1, 2].map(axis => Math.max(...places.map(place => place[axis])));
  // what was drawn on it: a photo, a stripe and a few lines, each a body of its own that does not reach past the card
  const slack = 0.004;
  const onIt = ([x, y, z]) => x > left - slack && x < right + slack && y > low - slack && y < high + slack && z > -slack;
  const drawn = new Set(bodiesOf(piece).filter(body => body.every(triangle => triangle.every(vertex => !isCard(vertex) && onIt(seen(vertex))))).flat(2));

  const edge = 0.07 * (high - low);
  const wide = right - left - 2 * edge, tall = high - low - 2 * edge;
  const points = [], corners = [];
  for (const [u, v] of [[0, 0], [1, 0], [0, 1], [1, 1]]) {
    const point = along(along(along(mean, across, left + edge + u * wide), up, high - edge - v * tall), facing, out);
    const nearest = [...front].reduce((best, vertex) => (Math.hypot(...minus(cornerOf(piece, vertex), point)) < Math.hypot(...minus(cornerOf(piece, best), point)) ? vertex : best));
    points.push(point);
    corners.push([[nearest, nearest, nearest], [1, 0, 0]]);
  }
  const patch = patchOf({ points, facings: points.map(() => facing), places: [[0, 0], [1, 0], [0, 1], [1, 1]], corners, index: [2, 3, 1, 2, 1, 0] }, piece);
  return { piece: without(piece, triangle => drawn.has(triangle[0])), patch, aspect: wide / tall };
}
