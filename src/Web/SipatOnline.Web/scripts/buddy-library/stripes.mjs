/**
 * The stripes of a shirt, cut straight. The source paints whole triangles, so its stripes have teeth and get lost on the
 * sleeves; here the cloth is cut where a stripe ends, level on the body and around each arm on the sleeves.
 */
import { bodiesOf } from './surface.mjs';

const groups = [['position', 3], ['normal', 3], ['paint', 4], ['finish', 4], ['tint', 4], ['grip', 4], ['joint', 4], ['weight', 4]];

/** how high the first stripe begins, how far out the first one of a sleeve does, and how wide they are */
const level = 0.716, wide = 0.058, shoulder = 0.262, wideOnSleeve = 0.037;

/** The piece with its striped shirt of one colour, and which vertices that shirt has: it is ironed before it gets its stripes. */
export function withoutStripes(piece, [one, other]) {
  // the shirt is the one cloth with both colours: a shoe has some of them too
  const shirt = bodiesOf(piece).filter(triangles => triangles.flat().every(vertex => piece.paint[vertex * 4] === one || piece.paint[vertex * 4] === other)).reduce((best, triangles) => (triangles.length > best.length ? triangles : best));
  const vertices = new Set(shirt.flat()), paint = Uint8Array.from(piece.paint);
  for (const vertex of vertices) paint.set([one, one], vertex * 4);
  return { plain: { ...piece, paint }, shirt: vertices };
}

export function striped(piece, shirt, [one, other]) {
  const lists = Object.fromEntries(groups.map(([group]) => [group, [...piece[group]]])), index = [], tucked = new Map(piece.tucked);
  const at = (group, vertex, part) => lists[group][vertex * 4 + part];
  const reach = vertex => Math.abs(lists.position[vertex * 3]), height = vertex => lists.position[vertex * 3 + 1];
  /** past 0 it is a sleeve: the seam goes from the shoulder down to under the arm, a little farther out there */
  const seam = vertex => reach(vertex) + 0.5 * (height(vertex) - 1.1) - 0.3;

  const between = new Map();
  /** the vertex where the line from one to another crosses, the same for the triangles on both sides */
  const cut = (a, b, share, line) => {
    const key = a < b ? `${a} ${b} ${line}` : `${b} ${a} ${line}`;
    if (between.has(key)) return between.get(key);
    const made = lists.position.length / 3, mixed = (group, size) => Array.from({ length: size }, (_, part) => lists[group][a * size + part] * (1 - share) + lists[group][b * size + part] * share);
    const pulls = new Map();
    for (const [vertex, much] of [[a, 1 - share], [b, share]]) for (let slot = 0; slot < 4; slot += 1) if (at('weight', vertex, slot) > 0) pulls.set(at('joint', vertex, slot), (pulls.get(at('joint', vertex, slot)) ?? 0) + at('weight', vertex, slot) * much);
    const strongest = [...pulls].sort((x, y) => y[1] - x[1]).slice(0, 4);
    lists.position.push(...mixed('position', 3));
    lists.normal.push(...mixed('normal', 3));
    for (const group of ['paint', 'finish', 'tint', 'grip']) lists[group].push(...mixed(group, 4).map(Math.round));
    lists.joint.push(...[0, 1, 2, 3].map(slot => strongest[slot]?.[0] ?? 0));
    lists.weight.push(...[0, 1, 2, 3].map(slot => strongest[slot]?.[1] ?? 0));
    between.set(key, made);
    return made;
  };
  /** the triangles on each side of the place where `of` is that much */
  const split = (triangles, of, line, name) => triangles.flatMap(corners => {
    const far = corners.map(vertex => of(vertex) - line), over = far.filter(value => value > 1e-6).length, under = far.filter(value => value < -1e-6).length;
    if (!over || !under) return [corners];
    const alone = far.findIndex(value => (over === 1 ? value > 1e-6 : value < -1e-6));
    const [a, b, c] = [0, 1, 2].map(step => corners[(alone + step) % 3]), [fa, fb, fc] = [0, 1, 2].map(step => far[(alone + step) % 3]);
    if (Math.abs(fb) <= 1e-6 || Math.abs(fc) <= 1e-6) {
      // it goes through a corner: two triangles are enough
      const [through, rest] = Math.abs(fb) <= 1e-6 ? [b, c] : [c, b], middle = cut(a, rest, fa / (fa - (Math.abs(fb) <= 1e-6 ? fc : fb)), name);
      return through === b ? [[a, b, middle], [middle, b, c]] : [[a, middle, c], [middle, b, c]];
    }
    const ab = cut(a, b, fa / (fa - fb), name), ac = cut(a, c, fa / (fa - fc), name);
    return [[a, ab, ac], [ab, b, c], [ab, c, ac]];
  });

  const mean = (corners, of) => corners.reduce((sum, vertex) => sum + of(vertex), 0) / 3;
  const whole = [];
  for (let corner = 0; corner < piece.index.length; corner += 3) {
    const corners = [...piece.index.subarray(corner, corner + 3)];
    if (corners.every(vertex => shirt.has(vertex))) whole.push(corners); else index.push(...corners);
  }
  const halves = split(whole, seam, 0, 'seam');
  let [sleeves, body] = [halves.filter(corners => mean(corners, seam) > 0), halves.filter(corners => mean(corners, seam) <= 0)];
  for (let line = 0; line < 14; line += 1) body = split(body, height, level + line * wide, `y${line}`);
  for (let line = 0; line < 8; line += 1) sleeves = split(sleeves, reach, shoulder + line * wideOnSleeve, `x${line}`);

  const painted = new Map();
  const paintAs = (corners, own) => index.push(...corners.map(vertex => {
    const key = `${vertex} ${own}`;
    if (!painted.has(key)) {
      painted.set(key, lists.position.length / 3);
      if (tucked.has(vertex)) tucked.set(painted.get(key), tucked.get(vertex));
      for (const [group, size] of groups) lists[group].push(...lists[group].slice(vertex * size, vertex * size + size));
      lists.paint.splice(-4, 4, own, own, lists.paint.at(-2), 0);
    }
    return painted.get(key);
  }));
  for (const corners of body) paintAs(corners, Math.floor((mean(corners, height) - level) / wide) & 1 ? other : one);
  for (const corners of sleeves) paintAs(corners, Math.floor((mean(corners, reach) - shoulder) / wideOnSleeve) & 1 ? other : one);
  return { ...Object.fromEntries(groups.map(([group]) => [group, piece[group].constructor.from(lists[group])])), index: Uint32Array.from(index), tucked };
}
