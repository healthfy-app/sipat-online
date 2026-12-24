/**
 * A QR Code (ISO/IEC 18004) of a short text, in byte mode with error correction M: up to 15% of it can be dirty or torn,
 * which is what a poster in a factory needs. It covers versions 1 to 10 (213 bytes), far more than an address takes.
 */
const VERSIONS: readonly { correction: number; blocks: number; data: number; alignment: readonly number[] }[] = [
  { correction: 10, blocks: 1, data: 16, alignment: [] },
  { correction: 16, blocks: 1, data: 28, alignment: [6, 18] },
  { correction: 26, blocks: 1, data: 44, alignment: [6, 22] },
  { correction: 18, blocks: 2, data: 64, alignment: [6, 26] },
  { correction: 24, blocks: 2, data: 86, alignment: [6, 30] },
  { correction: 16, blocks: 4, data: 108, alignment: [6, 34] },
  { correction: 18, blocks: 4, data: 124, alignment: [6, 22, 38] },
  { correction: 22, blocks: 4, data: 154, alignment: [6, 24, 42] },
  { correction: 22, blocks: 5, data: 182, alignment: [6, 26, 46] },
  { correction: 26, blocks: 5, data: 216, alignment: [6, 28, 50] },
];
const bit = (value: number, index: number): boolean => ((value >>> index) & 1) === 1;

/** Product in the field of 256 elements the code is made in (polynomial 0x11D). */
function multiply(a: number, b: number): number {
  let product = 0;
  for (let index = 7; index >= 0; index--) {
    product = (product << 1) ^ ((product >>> 7) * 0x11d);
    product ^= ((b >>> index) & 1) * a;
  }
  return product;
}

/** The Reed-Solomon correction of a block: what lets a reader rebuild what it cannot see. */
export function correctionOf(data: readonly number[], degree: number): number[] {
  const divisor = new Array<number>(degree).fill(0);
  divisor[degree - 1] = 1;
  let root = 1;
  for (let round = 0; round < degree; round++) {
    for (let index = 0; index < degree; index++) {
      divisor[index] = multiply(divisor[index], root);
      if (index + 1 < degree) divisor[index] ^= divisor[index + 1];
    }
    root = multiply(root, 2);
  }
  const rest = new Array<number>(degree).fill(0);
  for (const byte of data) {
    const factor = byte ^ (rest.shift() as number);
    rest.push(0);
    divisor.forEach((value, index) => { rest[index] ^= multiply(value, factor); });
  }
  return rest;
}

/** The 15 bits that say the correction level (M) and the mask, protected by their own code. */
export function formatBits(mask: number): number {
  let rest = mask;
  for (let round = 0; round < 10; round++) rest = (rest << 1) ^ ((rest >>> 9) * 0x537);
  return ((mask << 10) | rest) ^ 0x5412;
}

/** The 18 bits that say the version, from 7 on. */
export function versionBits(version: number): number {
  let rest = version;
  for (let round = 0; round < 12; round++) rest = (rest << 1) ^ ((rest >>> 11) * 0x1f25);
  return (version << 12) | rest;
}

const masks: readonly ((x: number, y: number) => boolean)[] = [
  (x, y) => (x + y) % 2 === 0, (_, y) => y % 2 === 0, x => x % 3 === 0, (x, y) => (x + y) % 3 === 0,
  (x, y) => (Math.floor(x / 3) + Math.floor(y / 2)) % 2 === 0, (x, y) => ((x * y) % 2) + ((x * y) % 3) === 0,
  (x, y) => (((x * y) % 2) + ((x * y) % 3)) % 2 === 0, (x, y) => (((x + y) % 2) + ((x * y) % 3)) % 2 === 0,
];

/** How hard a drawing is to read: long runs, full squares, what looks like a corner, too much of one colour. */
function penalty(dark: readonly (readonly boolean[])[]): number {
  const size = dark.length;
  let result = 0;
  let total = 0;
  for (let line = 0; line < size; line++) {
    for (const across of [true, false]) {
      let run = 0;
      let history = '';
      for (let index = 0; index < size; index++) {
        const value = across ? dark[line][index] : dark[index][line];
        run = index > 0 && value === (across ? dark[line][index - 1] : dark[index - 1][line]) ? run + 1 : 1;
        if (run === 5) result += 3;
        else if (run > 5) result += 1;
        history = (history + (value ? '1' : '0')).slice(-11);
        if (history === '10111010000' || history === '00001011101') result += 40;
      }
    }
    for (let index = 0; index < size; index++) {
      if (dark[line][index]) total++;
      if (line > 0 && index > 0 && dark[line][index] === dark[line - 1][index] && dark[line][index] === dark[line][index - 1] && dark[line][index] === dark[line - 1][index - 1]) result += 3;
    }
  }
  return result + Math.floor(Math.abs(total * 20 - size * size * 10) / (size * size)) * 10;
}

/** The smallest version that has room for so many bytes. */
function versionOf(length: number): number {
  const index = VERSIONS.findIndex((item, place) => length <= item.data - (place < 9 ? 2 : 3));
  if (index < 0) throw new Error('O endereço é longo demais para um QR Code.');
  return index + 1;
}

/** The text as bytes: mode, length, bytes, the end, and what fills the rest. */
function dataWords(bytes: readonly number[], version: number, capacity: number): number[] {
  const stream: number[] = [];
  const push = (value: number, length: number) => { for (let place = length - 1; place >= 0; place--) stream.push((value >>> place) & 1); };
  push(4, 4);
  push(bytes.length, version < 10 ? 8 : 16);
  bytes.forEach(byte => push(byte, 8));
  push(0, Math.min(4, capacity * 8 - stream.length));
  push(0, (8 - (stream.length % 8)) % 8);
  for (let pad = 0xec; stream.length < capacity * 8; pad ^= 0xec ^ 0x11) push(pad, 8);
  return Array.from({ length: capacity }, (_, place) => stream.slice(place * 8, place * 8 + 8).reduce((value, next) => (value << 1) | next, 0));
}

/** In blocks, each with its correction, and woven together: a stain spoils a little of each instead of one whole block. */
function weave(codewords: readonly number[], blocks: number, correction: number): number[] {
  const short = Math.floor(codewords.length / blocks);
  const parts: number[][] = [];
  for (let block = 0, at = 0; block < blocks; block++) {
    const length = short + (block >= blocks - (codewords.length % blocks) ? 1 : 0);
    parts.push(codewords.slice(at, at + length));
    at += length;
  }
  const corrections = parts.map(part => correctionOf(part, correction));
  const woven: number[] = [];
  for (let place = 0; place <= short; place++) parts.forEach(part => { if (place < part.length) woven.push(part[place]); });
  for (let place = 0; place < correction; place++) corrections.forEach(part => woven.push(part[place]));
  return woven;
}

/** The drawing: what is dark, and what is of the pattern itself, that the text and the mask leave alone. */
function blankDrawing(size: number) {
  const dark = Array.from({ length: size }, () => new Array<boolean>(size).fill(false));
  const fixed = Array.from({ length: size }, () => new Array<boolean>(size).fill(false));
  const set = (x: number, y: number, value: boolean) => { dark[y][x] = value; fixed[y][x] = true; };
  return { size, dark, fixed, set };
}
type Drawing = ReturnType<typeof blankDrawing>;

/** The dotted lines and the three corners a reader finds the code by. */
function drawFinders({ size, set }: Drawing) {
  for (let place = 0; place < size; place++) { set(6, place, place % 2 === 0); set(place, 6, place % 2 === 0); }
  for (const [cx, cy] of [[3, 3], [size - 4, 3], [3, size - 4]]) {
    for (let dy = -4; dy <= 4; dy++) for (let dx = -4; dx <= 4; dx++) {
      const distance = Math.max(Math.abs(dx), Math.abs(dy));
      const [x, y] = [cx + dx, cy + dy];
      if (x >= 0 && x < size && y >= 0 && y < size) set(x, y, distance !== 2 && distance !== 4);
    }
  }
}

/** The small squares that keep a bigger code straight, where the corners are not. */
function drawAlignment({ set }: Drawing, alignment: readonly number[]) {
  const last = alignment.length - 1;
  alignment.forEach((cy, row) => alignment.forEach((cx, column) => {
    if ((row === 0 && column === 0) || (row === 0 && column === last) || (row === last && column === 0)) return;
    for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) set(cx + dx, cy + dy, Math.max(Math.abs(dx), Math.abs(dy)) !== 1);
  }));
}

/** The correction level and the mask, written twice beside the corners. */
function drawFormat({ size, set }: Drawing, mask: number) {
  const bits = formatBits(mask);
  for (let place = 0; place <= 5; place++) set(8, place, bit(bits, place));
  set(8, 7, bit(bits, 6)); set(8, 8, bit(bits, 7)); set(7, 8, bit(bits, 8));
  for (let place = 9; place < 15; place++) set(14 - place, 8, bit(bits, place));
  for (let place = 0; place < 8; place++) set(size - 1 - place, 8, bit(bits, place));
  for (let place = 8; place < 15; place++) set(8, size - 15 + place, bit(bits, place));
  set(8, size - 8, true);
}

function drawVersion({ size, set }: Drawing, version: number) {
  if (version < 7) return;
  const bits = versionBits(version);
  for (let place = 0; place < 18; place++) {
    const [a, b] = [size - 11 + (place % 3), Math.floor(place / 3)];
    set(a, b, bit(bits, place));
    set(b, a, bit(bits, place));
  }
}

/** The text goes in from the right, two columns at a time, up and down, around what is fixed. */
function placeWords({ size, dark, fixed }: Drawing, words: readonly number[]) {
  let place = 0;
  for (let right = size - 1; right >= 1; right -= 2) {
    if (right === 6) right = 5;
    for (let step = 0; step < size; step++) for (const x of [right, right - 1]) {
      const y = ((right + 1) & 2) === 0 ? size - 1 - step : step;
      if (!fixed[y][x] && place < words.length * 8) { dark[y][x] = bit(words[place >>> 3], 7 - (place & 7)); place++; }
    }
  }
}

/** The mask that leaves the drawing easiest to read, the one the code is drawn with. */
function bestMasked(drawing: Drawing): boolean[][] {
  const { dark, fixed } = drawing;
  const masked = (mask: number) => dark.map((line, y) => line.map((value, x) => (fixed[y][x] ? value : value !== masks[mask](x, y))));
  let best = { mask: 0, score: Infinity };
  for (let mask = 0; mask < 8; mask++) {
    drawFormat(drawing, mask);
    const score = penalty(masked(mask));
    if (score < best.score) best = { mask, score };
  }
  drawFormat(drawing, best.mask);
  return masked(best.mask);
}

/** The squares of the code, line by line: true is dark. The quiet margin around it is of who draws it. */
export function qrMatrix(text: string): boolean[][] {
  const bytes = [...new TextEncoder().encode(text)];
  const version = versionOf(bytes.length);
  const { correction, blocks, data: capacity, alignment } = VERSIONS[version - 1];
  const words = weave(dataWords(bytes, version, capacity), blocks, correction);

  const drawing = blankDrawing(version * 4 + 17);
  drawFinders(drawing);
  drawAlignment(drawing, alignment);
  drawFormat(drawing, 0);
  drawVersion(drawing, version);
  placeWords(drawing, words);
  return bestMasked(drawing);
}

/** The code as one SVG path of unit squares (a run of a line is one piece), to be drawn in a box of its size. */
export function qrPath(matrix: readonly (readonly boolean[])[]): string {
  return matrix.map((line, y) => {
    let path = '';
    for (let x = 0; x < line.length; x++) {
      if (!line[x]) continue;
      const start = x;
      while (line[x + 1]) x++;
      path += `M${start} ${y}h${x - start + 1}v1h-${x - start + 1}z`;
    }
    return path;
  }).join('');
}
