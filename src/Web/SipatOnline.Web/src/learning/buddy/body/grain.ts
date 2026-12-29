import { DataArrayTexture, LinearFilter, LinearMipmapLinearFilter, RepeatWrapping, RGBAFormat, UnsignedByteType } from 'three';
import { stuffs, type Stuff } from './stuffs';

/**
 * What is seen of each material up close: the threads of a cloth, the slanted ribs of a pair of jeans, the creases of a
 * leather. They are small squares that repeat, one for each material, drawn here once: no file is downloaded for them.
 * From far away the graphics card shows their average, which is a smooth surface.
 *
 * Of each point, a byte each: how much it leans across and up, how deep it is (0 is the bottom of a crease) and how
 * much lighter or darker than the rest it is (128 is the same).
 */
const side = 128;

/** how much of a character one square covers, in metres */
export const squareOf: Record<Stuff, number> = { smooth: 0.1, cloth: 0.118, denim: 0.092, leather: 0.15, tape: 0.075, rubber: 0.12, hair: 0.1, curls: 0.14 };

/** The same number for the same place, any from 0 to 1. */
const anyAt = (x: number, y: number, seed: number) => {
  const mixed = Math.sin((x * 127.1 + y * 311.7 + seed * 74.7)) * 43758.5453;
  return mixed - Math.floor(mixed);
};
const wrapped = (value: number, size: number) => ((value % size) + size) % size;
/** Soft spots, `cells` of them across the square, that meet at its edges. */
function spots(x: number, y: number, cells: number, seed: number) {
  const px = x * cells, py = y * cells, column = Math.floor(px), row = Math.floor(py);
  const ease = (t: number) => t * t * (3 - 2 * t), fx = ease(px - column), fy = ease(py - row);
  const at = (i: number, j: number) => anyAt(wrapped(column + i, cells), wrapped(row + j, cells), seed);
  return (at(0, 0) * (1 - fx) + at(1, 0) * fx) * (1 - fy) + (at(0, 1) * (1 - fx) + at(1, 1) * fx) * fy;
}
/** The top of a round thread, from 0 at its sides to 1 in the middle. */
const round = (across: number) => Math.sqrt(Math.max(0, 1 - (2 * across - 1) ** 2));

interface Seen { high: number; tone: number }

/** One thread over, one under. */
function weave(x: number, y: number): Seen {
  const threads = 14, u = x * threads, v = y * threads, column = Math.floor(u), row = Math.floor(v), fu = u - column, fv = v - row;
  const over = (column + row) % 2 === 0;
  const [across, length] = over ? [fu, fv] : [fv, fu];
  // it comes up from under its neighbour, goes over this one and down again
  const high = round(across * 0.92 + 0.04) * (0.45 + 0.55 * Math.sin(Math.PI * length));
  const own = over ? anyAt(column, 3, 1) : anyAt(row, 7, 2);
  return { high: high * 0.94 + 0.06 * spots(x, y, 64, 5), tone: (own - 0.5) * 0.14 + (spots(x, y, 28, 9) - 0.5) * 0.3 };
}

/** Each thread over three and under one, each a step from the one beside it: the slanted ribs of denim, with the white thread showing between them. */
function twill(x: number, y: number): Seen {
  const threads = 16, u = x * threads, v = y * threads, column = Math.floor(u), row = Math.floor(v), fu = u - column, fv = v - row;
  const step = wrapped(row + column, 4), under = step === 3;
  const length = (step + fv) / 3;
  const high = under ? 0.3 * round(fv) : round(fu * 0.9 + 0.05) * (0.55 + 0.45 * Math.sin(Math.PI * length));
  // the thread is thicker and darker here and there, all along
  const uneven = anyAt(column, 1, 11) * 0.6 + spots(x, y, 6, 13) * 0.4;
  return { high: high * 0.95 + 0.05 * spots(x, y, 64, 15), tone: (under ? 0.5 : 0) + (uneven - 0.5) * 0.5 };
}

/** Small pads with a crease around each. */
function hide(x: number, y: number): Seen {
  const cells = 11, px = x * cells, py = y * cells, column = Math.floor(px), row = Math.floor(py);
  let nearest = 9, second = 9;
  for (let j = -1; j <= 1; j += 1) for (let i = -1; i <= 1; i += 1) {
    const cx = wrapped(column + i, cells), cy = wrapped(row + j, cells);
    const far = Math.hypot(column + i + 0.15 + 0.7 * anyAt(cx, cy, 21) - px, row + j + 0.15 + 0.7 * anyAt(cx, cy, 22) - py);
    if (far < nearest) { second = nearest; nearest = far; } else if (far < second) second = far;
  }
  const crease = Math.min(1, (second - nearest) / 0.32);
  return { high: Math.sqrt(crease) * (0.85 + 0.15 * spots(x, y, 22, 23)), tone: (spots(x, y, 5, 24) - 0.5) * 0.5 };
}

/** The small cells that send the light back, in rows, each a step from the ones above it. */
function cells(x: number, y: number): Seen {
  const across = 10, down = 12, row = Math.floor(y * down), px = x * across + (row % 2) * 0.5, py = y * down;
  const dx = Math.abs(px - Math.floor(px) - 0.5), dy = Math.abs(py - row - 0.5);
  const edge = Math.max(dx * 1.02, dy * 0.62 + dx * 0.52);
  return { high: Math.min(1, Math.max(0, (0.5 - edge) / 0.09)), tone: (anyAt(wrapped(Math.floor(px), across), row, 31) - 0.5) * 0.35 };
}

/** Threads of hair side by side, thick and thin, that change little along them. */
function threads(x: number, y: number): Seen {
  const bent = x + 0.004 * Math.sin(y * 2 * Math.PI + x * 6 * Math.PI);
  const lock = (count: number, seed: number) => {
    const u = wrapped(bent * count, count), at = Math.floor(u), own = anyAt(at, seed, seed + 1);
    return { high: round((u - at) * 0.94 + 0.03), tone: own - 0.5, soft: spots(at / count, y, count, seed) - 0.5 };
  };
  const [wide, thin, fine] = [lock(7, 51), lock(19, 53), lock(43, 57)];
  return { high: 0.4 * wide.high + 0.34 * thin.high + 0.26 * fine.high, tone: 0.45 * wide.tone + 0.45 * thin.tone + 0.55 * fine.tone + 0.3 * thin.soft };
}

/** Soft tufts, `many` of them across the square: how high it is here, and which tuft it is. */
function tufts(x: number, y: number, many: number, seed: number) {
  const px = x * many, py = y * many, column = Math.floor(px), row = Math.floor(py);
  let nearest = 9, own = 0;
  for (let j = -1; j <= 1; j += 1) for (let i = -1; i <= 1; i += 1) {
    const cx = wrapped(column + i, many), cy = wrapped(row + j, many);
    const far = Math.hypot(column + i + anyAt(cx, cy, seed) - px, row + j + anyAt(cx, cy, seed + 1) - py);
    if (far < nearest) { nearest = far; own = anyAt(cx, cy, seed + 2); }
  }
  return { high: Math.max(0, 1 - nearest * nearest * 1.15), own: own - 0.5 };
}

/** Tight curls: from here one sees no hair, only small tufts on larger ones. */
function coils(x: number, y: number): Seen {
  const bent = [x + 0.02 * (spots(x, y, 12, 65) - 0.5), y + 0.02 * (spots(x, y, 12, 66) - 0.5)];
  const [large, small] = [tufts(bent[0], bent[1], 9, 61), tufts(bent[0], bent[1], 23, 71)];
  return { high: 0.46 * large.high + 0.38 * small.high + 0.16 * spots(x, y, 64, 67), tone: 0.5 * large.own + 0.6 * small.own };
}

const drawn: Record<Stuff, (x: number, y: number) => Seen> = {
  smooth: () => ({ high: 1, tone: 0 }), cloth: weave, denim: twill, leather: hide, tape: cells,
  hair: threads, curls: coils,
  rubber: (x, y) => ({ high: 0.4 + 0.6 * spots(x, y, 32, 41), tone: 0 }),
};

function drawSquares(): Uint8Array {
  const all = new Uint8Array(side * side * 4 * stuffs.length), high = new Float32Array(side * side);
  stuffs.forEach((stuff, layer) => {
    const start = layer * side * side * 4;
    for (let y = 0; y < side; y += 1) for (let x = 0; x < side; x += 1) {
      const seen = drawn[stuff]((x + 0.5) / side, (y + 0.5) / side);
      high[y * side + x] = seen.high;
      all[start + (y * side + x) * 4 + 2] = Math.round(255 * Math.max(0, Math.min(1, seen.high)));
      all[start + (y * side + x) * 4 + 3] = Math.round(127.5 + 127.5 * Math.max(-1, Math.min(1, seen.tone)));
    }
    const at = (x: number, y: number) => high[wrapped(y, side) * side + wrapped(x, side)];
    const lean = (value: number) => Math.round(127.5 + 127.5 * Math.max(-1, Math.min(1, value)));
    for (let y = 0; y < side; y += 1) for (let x = 0; x < side; x += 1) {
      const place = start + (y * side + x) * 4;
      all[place] = lean((at(x + 1, y) - at(x - 1, y)) * 1.6);
      all[place + 1] = lean((at(x, y + 1) - at(x, y - 1)) * 1.6);
    }
  });
  return all;
}

let squares: Uint8Array | null = null;

/** The squares of every material, one over the other in the order of `stuffs`; whoever asks lets them go. */
export function grainTexture(): DataArrayTexture {
  squares ??= drawSquares();
  const texture = new DataArrayTexture(squares, side, side, stuffs.length);
  texture.format = RGBAFormat;
  texture.type = UnsignedByteType;
  texture.wrapS = texture.wrapT = RepeatWrapping;
  texture.magFilter = LinearFilter;
  texture.minFilter = LinearMipmapLinearFilter;
  texture.generateMipmaps = true;
  texture.anisotropy = 4;
  texture.needsUpdate = true;
  return texture;
}
