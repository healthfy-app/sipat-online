/**
 * The company's logo: a patch of its own, on the hard hat and on the badge.
 *
 * No file carries a logo: the screen draws each company's own, on a patch that only says where it goes. A patch is a few
 * triangles lying just above the surface, pulled by the same bones as what is under them, with coordinates of their own
 * that run from one corner of the logo's picture to the other (see brand.ts and buddyScene.ts).
 */
import { values } from './glb.mjs';

/** how far above the surface a patch lies */
const patchLift = 0.006;
const minus = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
const along = (a, b, much) => [a[0] + b[0] * much, a[1] + b[1] * much, a[2] + b[2] * much];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const unit = a => { const size = Math.hypot(a[0], a[1], a[2]) || 1; return [a[0] / size, a[1] / size, a[2] / size]; };

/** The triangles of a mesh of a whole file, and what pulls each of its corners. */
function surfaceOf(source, name) {
  const node = source.json.nodes.find(item => item.mesh !== undefined && item.name === name);
  const primitives = node && source.json.meshes[node.mesh].primitives;
  if (primitives?.length !== 1) throw new Error(`${name}: a mesh of one piece was expected`);
  const position = values(source, primitives[0].attributes.POSITION);
  return {
    position, joint: values(source, primitives[0].attributes.JOINTS_0), weight: values(source, primitives[0].attributes.WEIGHTS_0), index: values(source, primitives[0].indices),
    corner: at => [position[at * 3], position[at * 3 + 1], position[at * 3 + 2]],
  };
}

/** Where a ray first touches the surface: how far, on which triangle, how much of each of its corners, and which way it faces there. */
function touch(surface, from, towards) {
  let nearest = null;
  for (let at = 0; at < surface.index.length; at += 3) {
    const first = surface.corner(surface.index[at]);
    const side1 = minus(surface.corner(surface.index[at + 1]), first), side2 = minus(surface.corner(surface.index[at + 2]), first);
    const p = cross(towards, side2), det = dot(side1, p);
    if (Math.abs(det) < 1e-12) continue;
    const t = minus(from, first), u = dot(t, p) / det;
    if (u < 0 || u > 1) continue;
    const q = cross(t, side1), v = dot(towards, q) / det;
    if (v < 0 || u + v > 1) continue;
    const far = dot(side2, q) / det;
    if (far > 0 && (!nearest || far < nearest.far)) nearest = { far, at, share: [1 - u - v, u, v], facing: unit(cross(side1, side2)), point: along(from, towards, far) };
  }
  return nearest;
}

/** The bones that pull a point of a triangle: those of its corners, each by how near the point is to it. */
function pullAt(surface, corners, share) {
  const pulls = new Map();
  corners.forEach((corner, k) => {
    for (let slot = 0; slot < 4; slot += 1) {
      const much = surface.weight[corner * 4 + slot] * share[k];
      if (much > 0) pulls.set(surface.joint[corner * 4 + slot], (pulls.get(surface.joint[corner * 4 + slot]) ?? 0) + much);
    }
  });
  const strongest = [...pulls].sort((a, b) => b[1] - a[1]).slice(0, 4);
  return { joint: [0, 1, 2, 3].map(slot => strongest[slot]?.[0] ?? 0), weight: [0, 1, 2, 3].map(slot => strongest[slot]?.[1] ?? 0) };
}

/**
 * The sticker on the front of the hard hat. A grid is dropped on the dome from the front, so that seen from the front
 * the logo is not bent, however the dome curves under it. It goes from just above the brim up to where the dome turns
 * away from who looks; the ridge, which came down the front as far as the brim, now ends behind it (`behind`).
 */
export function hatSticker(source) {
  const dome = surfaceOf(source, 'Hard Hat');
  let left = Infinity, right = -Infinity, low = Infinity, high = -Infinity;
  for (let at = 0; at < dome.position.length; at += 3) {
    left = Math.min(left, dome.position[at]); right = Math.max(right, dome.position[at]);
    low = Math.min(low, dome.position[at + 1]); high = Math.max(high, dome.position[at + 1]);
  }
  const middle = (left + right) / 2, half = 0.2, bottom = low + 0.098;
  const drop = (x, y) => touch(dome, [x, y, 5], [0, 0, -1]);
  let top = bottom;
  // no taller than a label is: on the taller domes it would go on up as a white wall
  for (let y = bottom; y < Math.min(high, bottom + (2 * half) / 1.6); y += 0.004) {
    const there = drop(middle, y);
    if (!there || there.facing[2] < 0.6) break;
    top = y;
  }
  const columns = 8, rows = 6;
  const points = [], pulls = [];
  for (let row = 0; row <= rows; row += 1) for (let column = 0; column <= columns; column += 1) {
    const there = drop(middle + (column / columns - 0.5) * 2 * half, bottom + (row / rows) * (top - bottom));
    if (!there) throw new Error('the sticker of the hard hat falls off the dome');
    points.push(there.point);
    pulls.push(pullAt(dome, [0, 1, 2].map(k => dome.index[there.at + k]), there.share));
  }
  const at = (column, row) => points[Math.max(0, Math.min(rows, row)) * (columns + 1) + Math.max(0, Math.min(columns, column))];
  const patch = { name: 'Logo', position: [], normal: [], uv: [], joint: [], weight: [], index: [], extras: { logo: 'sticker', aspect: (2 * half) / (top - bottom) } };
  for (let row = 0; row <= rows; row += 1) for (let column = 0; column <= columns; column += 1) {
    // which way the patch faces at each point comes from the points around it: smooth, whatever the facets under it
    const facing = unit(cross(minus(at(column + 1, row), at(column - 1, row)), minus(at(column, row + 1), at(column, row - 1))));
    patch.position.push(...along(at(column, row), facing, patchLift));
    patch.normal.push(...facing);
    patch.uv.push(column / columns, 1 - row / rows);
    patch.joint.push(...pulls[row * (columns + 1) + column].joint);
    patch.weight.push(...pulls[row * (columns + 1) + column].weight);
  }
  for (let row = 0; row < rows; row += 1) for (let column = 0; column < columns; column += 1) {
    const corner = row * (columns + 1) + column;
    patch.index.push(corner, corner + 1, corner + columns + 2, corner, corner + columns + 2, corner + columns + 1);
  }
  return { patch, behind: at(columns / 2, rows)[2] - 0.05 };
}

/** The face of the badge: the logo goes on the white card, a little in from its edges. */
export function badgeFace(source) {
  const card = surfaceOf(source, 'Badge');
  const count = card.position.length / 3;
  const centre = [0, 1, 2].map(axis => { let sum = 0; for (let item = 0; item < count; item += 1) sum += card.position[item * 3 + axis]; return sum / count; });
  // the triangles that face away from the body are the front of the card
  const outward = unit([centre[0], 0, centre[2]]);
  let facing = [0, 0, 0];
  const front = new Set();
  for (let at = 0; at < card.index.length; at += 3) {
    const first = card.corner(card.index[at]);
    const lying = cross(minus(card.corner(card.index[at + 1]), first), minus(card.corner(card.index[at + 2]), first));
    if (dot(unit(lying), outward) < 0.7) continue;
    facing = along(facing, lying, 1);
    for (let k = 0; k < 3; k += 1) front.add(card.index[at + k]);
  }
  if (!front.size) throw new Error('the badge has no front');
  facing = unit(facing);
  const up = unit(along([0, 1, 0], facing, -facing[1]));
  const across = cross(up, facing);
  const reach = { left: Infinity, right: -Infinity, low: Infinity, high: -Infinity, out: -Infinity };
  for (const corner of front) {
    const from = minus(card.corner(corner), centre);
    reach.left = Math.min(reach.left, dot(from, across)); reach.right = Math.max(reach.right, dot(from, across));
    reach.low = Math.min(reach.low, dot(from, up)); reach.high = Math.max(reach.high, dot(from, up));
    reach.out = Math.max(reach.out, dot(from, facing));
  }
  const edge = 0.08 * (reach.high - reach.low);
  const wide = reach.right - reach.left - 2 * edge, tall = reach.high - reach.low - 2 * edge;
  const patch = { name: 'Logo', position: [], normal: [], uv: [], joint: [], weight: [], index: [2, 3, 1, 2, 1, 0], extras: { logo: 'card', aspect: wide / tall } };
  for (const [u, v] of [[0, 0], [1, 0], [0, 1], [1, 1]]) {
    const flat = along(along(centre, across, reach.left + edge + u * wide), up, reach.high - edge - v * tall);
    // each corner of the patch is pulled as the corner of the card nearest to it
    let nearest = -1, near = Infinity;
    for (const corner of front) { const far = Math.hypot(...minus(card.corner(corner), along(flat, facing, reach.out))); if (far < near) { near = far; nearest = corner; } }
    patch.position.push(...along(flat, facing, reach.out + patchLift));
    patch.normal.push(...facing);
    patch.uv.push(u, v);
    patch.joint.push(...[0, 1, 2, 3].map(slot => card.joint[nearest * 4 + slot]));
    patch.weight.push(...[0, 1, 2, 3].map(slot => card.weight[nearest * 4 + slot]));
  }
  return patch;
}
