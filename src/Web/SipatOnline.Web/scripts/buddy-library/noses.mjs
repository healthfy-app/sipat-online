/**
 * The noses: small and soft, as everything else on the face. The ones of the source are those of a grown person, with
 * nostrils and wings, and between the eyes of a doll they were a caricature, above all on dark skin. Here each one is a
 * little ball that comes out of the face without an edge: rounder, longer or wider, and never a joke about anybody.
 */
import { shaded } from './shade.mjs';

/** where the ball is, up the face: halfway between the eyes and the mouth */
const high = 1.488;
/**
 * Of each nose, in metres: half of how wide the ball is, how far it goes down and how far out it comes; `round`, how far
 * up the ball itself goes; and `up`, how far up the bridge goes, and `bridge`, how much of the nose it is (0 is only the ball).
 */
const forms = {
  reto: { wide: 0.036, tall: 0.03, out: 0.04, round: 0.036, up: 0.12, bridge: 0.5 },
  delicado: { wide: 0.031, tall: 0.026, out: 0.033, round: 0.03, up: 0.1, bridge: 0.34 },
  largo: { wide: 0.045, tall: 0.03, out: 0.037, round: 0.034, up: 0.11, bridge: 0.38 },
  achatado: { wide: 0.04, tall: 0.028, out: 0.029, round: 0.032, up: 0.09, bridge: 0.26 },
  fino: { wide: 0.029, tall: 0.03, out: 0.041, round: 0.036, up: 0.125, bridge: 0.56 },
  comprido: { wide: 0.033, tall: 0.039, out: 0.043, round: 0.042, up: 0.13, bridge: 0.58 },
  arrebitado: { wide: 0.032, tall: 0.034, out: 0.045, round: 0.03, up: 0.11, bridge: 0.3 },
  aquilino: { wide: 0.033, tall: 0.036, out: 0.043, round: 0.044, up: 0.13, bridge: 0.76 },
  batata: { wide: 0.044, tall: 0.036, out: 0.044, round: 0.04, up: 0.09, bridge: 0.12 },
  botao: { wide: 0.036, tall: 0.032, out: 0.039, round: 0.032, up: 0.07, bridge: 0 },
  forte: { wide: 0.041, tall: 0.036, out: 0.046, round: 0.04, up: 0.13, bridge: 0.6 },
};

/** The front of the face, as it is: what the skin has in front of a place across and up from the middle of the nose: how near it is, how it leans across and up, and its light. */
function frontOf(skin) {
  const { position, normal, paint, index } = skin, front = [];
  for (let at = 0; at < index.length; at += 3) {
    const corners = [...index.subarray(at, at + 3)];
    if (corners.every(vertex => position[vertex * 3 + 2] > 0.3 && Math.abs(position[vertex * 3]) < 0.2 && Math.abs(position[vertex * 3 + 1] - high) < 0.22)) front.push(corners);
  }
  const placeOf = vertex => [position[vertex * 3], position[vertex * 3 + 1] - high];
  return (x, y) => {
    let best = null;
    for (const corners of front) {
      const [[ax, ay], [bx, by], [cx, cy]] = corners.map(placeOf), whole = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay);
      const second = ((x - ax) * (cy - ay) - (cx - ax) * (y - ay)) / whole, third = ((bx - ax) * (y - ay) - (x - ax) * (by - ay)) / whole, inside = Math.min(1 - second - third, second, third);
      if (!best || inside > best.inside) best = { corners, inside, shares: [1 - second - third, second, third] };
    }
    const of = value => best.corners.reduce((sum, vertex, at) => sum + value(vertex) * best.shares[at], 0);
    const deep = of(vertex => normal[vertex * 3 + 2]);
    return { near: of(vertex => position[vertex * 3 + 2]), across: -of(vertex => normal[vertex * 3]) / deep, up: -of(vertex => normal[vertex * 3 + 1]) / deep, light: of(vertex => paint[vertex * 4 + 2]) };
  };
}

const smooth = (from, to, value) => { const t = Math.max(0, Math.min(1, (value - from) / (to - from))); return t * t * (3 - 2 * t); };
/** how far a place is from an egg of these three radii */
function toEgg(x, y, z, wide, tall, deep) {
  const near = Math.hypot(x / wide, y / tall, z / deep), pace = Math.hypot(x / wide ** 2, y / tall ** 2, z / deep ** 2);
  return pace ? near * (near - 1) / pace : -Math.min(wide, tall, deep);
}
/** the nearer of two, with no edge where they meet */
const melted = (a, b, soft) => { const share = Math.max(soft - Math.abs(a - b), 0) / soft; return Math.min(a, b) - share * share * soft / 4; };

/** How far the nose comes out of the face, across and up from its middle. */
function outOf({ wide, tall, out, round, up, bridge }) {
  const deep = out * 0.78, near = out - deep;
  const ball = (x, y) => {
    let z = 0.12;
    for (let step = 0; step < 60; step += 1) { const far = melted(z, toEgg(x, y, z - near, wide, tall, deep), 0.034); if (far < 1e-6) break; z -= far * 0.8; }
    return z;
  };
  const most = ball(0, 0), soft = Math.min(1, 0.4 + bridge);
  return (x, y) => {
    if (y <= 0) return ball(x, y);
    // over its middle it is the same nose, lower and narrower little by little, until between the eyes there is none
    const top = Math.exp(-((y / round) ** 2)) * soft + (ball(0, y * tall / round) / most) * (1 - soft), left = (1 - bridge) * top + bridge * smooth(up, 0, y);
    return ball(x / (0.62 + 0.38 * top), 0) * left;
  };
}

const around = 36, rings = 18;

/** The nose, in the form of a piece of the source; `like` is the one it had there. Its paint is the one of the face under it: nobody sees where one ends. */
export function noseOf(id, skin, like) {
  const form = forms[id], face = frontOf(skin), out = outOf(form);
  const wide = form.wide + 0.052, tall = [form.tall + 0.046, form.up + 0.03];
  const farOf = (x, y) => Math.hypot(x / wide, y / tall[y > 0 ? 1 : 0]);
  /** to its edge it comes down to the skin, and lies on it */
  const over = (x, y) => out(x, y) * (1 - smooth(0.6, 0.95, farOf(x, y)));
  const position = [], normal = [], index = [], own = [], far = [];
  const add = (x, y) => {
    const under = face(x, y), step = 0.0012, edge = farOf(x, y);
    const across = under.across + (over(x + step, y) - over(x - step, y)) / (2 * step), up = under.up + (over(x, y + step) - over(x, y - step)) / (2 * step), long = Math.hypot(across, up, 1);
    position.push(x, y + high, under.near + over(x, y) + 0.0006 - 0.0024 * smooth(0.95, 1, edge));
    normal.push(-across / long, -up / long, 1 / long); own.push(under.light); far.push(edge);
  };
  add(0, 0);
  for (let ring = 1; ring <= rings; ring += 1) for (let side = 0; side < around; side += 1) {
    const turn = 2 * Math.PI * side / around, share = (ring / rings) ** 0.92;
    add(Math.cos(turn) * wide * share, Math.sin(turn) * tall[Math.sin(turn) > 0 ? 1 : 0] * share);
  }
  const place = (ring, side) => (ring ? 1 + (ring - 1) * around + side % around : 0);
  for (let ring = 0; ring < rings; ring += 1) for (let side = 0; side < around; side += 1) {
    index.push(place(ring, side), place(ring + 1, side), place(ring + 1, side + 1));
    if (ring) index.push(place(ring, side), place(ring + 1, side + 1), place(ring, side + 1));
  }
  const count = position.length / 3, spread = group => Uint8Array.from({ length: count * 4 }, (_, at) => like[group][at % 4]);
  const paint = spread('paint');
  for (let vertex = 0; vertex < count; vertex += 1) { paint[vertex * 4 + 2] = 128; paint[vertex * 4 + 3] = 0; }
  const piece = { position: Float32Array.from(position), normal: Float32Array.from(normal), paint, finish: spread('finish'), tint: spread('tint'), grip: spread('grip'), index: Uint32Array.from(index) };
  // the ball keeps some of the light from what is around it; at the edge there is only the light of the face
  const lit = shaded(piece, { reach: 0.05, kept: 1, floor: 0.55 }).paint;
  for (let vertex = 0; vertex < count; vertex += 1) paint[vertex * 4 + 2] = Math.round(own[vertex] * (1 - (1 - lit[vertex * 4 + 2] / 128) * (1 - smooth(0.45, 0.85, far[vertex]))));
  return piece;
}

/** What is worn on a nose, taken from where it was on the one of the source to the same place on this one, and smaller. */
export function onNose(item, id, skin, piece) {
  const form = forms[id], front = frontOf(skin), face = (x, y) => front(x, y).near, out = outOf(form), on = (x, y) => face(x, y) + out(x, y);
  const [x, y, z, size] = {
    'argola-nariz': [form.wide * 0.98, -0.006, on(form.wide * 0.9, -0.006) + 0.003, 0.74],
    'pontinho-nariz': [form.wide * 0.74, 0.004, on(form.wide * 0.74, 0.004) + 0.002, 0.8],
    septo: [0, -form.tall - 0.008, face(0, -form.tall) + form.out * 0.62, 0.6],
  }[item];
  const middle = [0, 1, 2].map(axis => { let low = 9, up = -9; for (let at = axis; at < piece.position.length; at += 3) { low = Math.min(low, piece.position[at]); up = Math.max(up, piece.position[at]); } return (low + up) / 2; });
  const there = [x, y + high, z];
  return { ...piece, position: piece.position.map((value, at) => there[at % 3] + (value - middle[at % 3]) * size) };
}

/** How much nearer the glasses are than on a tall nose, in metres: they go back to rest on this one, and their temples get shorter by as much. */
const back = 0.037;
export const nearer = piece => ({ ...piece, position: piece.position.map((value, at) => (at % 3 === 2 ? value - back * smooth(0.16, 0.36, value) : value)) });
