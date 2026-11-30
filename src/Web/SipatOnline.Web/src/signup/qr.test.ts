import { describe, expect, it } from 'vitest';
import { correctionOf, formatBits, qrMatrix, qrPath, versionBits } from './qr';

const ALIGNMENT: Record<number, number[]> = { 1: [], 2: [6, 18], 3: [6, 22], 4: [6, 26], 5: [6, 30], 6: [6, 34], 7: [6, 22, 38], 8: [6, 24, 42], 9: [6, 26, 46], 10: [6, 28, 50] };
const BLOCKS: Record<number, [number, number, number]> = { 1: [10, 1, 16], 2: [16, 1, 28], 3: [26, 1, 44], 4: [18, 2, 64], 5: [24, 2, 86], 6: [16, 4, 108], 7: [18, 4, 124], 8: [22, 4, 154], 9: [22, 5, 182], 10: [26, 5, 216] };

/** Reads a code back the way a phone does, from the drawing alone: format, mask, blocks and bytes. */
function read(matrix: boolean[][]): string {
  const size = matrix.length;
  const version = (size - 17) / 4;
  let format = 0;
  for (let place = 14; place >= 9; place--) format = (format << 1) | Number(matrix[8][14 - place]);
  for (const [x, y] of [[7, 8], [8, 8], [8, 7]]) format = (format << 1) | Number(matrix[y][x]);
  for (let place = 5; place >= 0; place--) format = (format << 1) | Number(matrix[place][8]);
  const mask = ((format ^ 0x5412) >>> 10) & 7;
  expect((format ^ 0x5412) >>> 13).toBe(0);

  const fixed = (x: number, y: number) => {
    if (x === 6 || y === 6) return true;
    if ((x < 9 && y < 9) || (x >= size - 8 && y < 9) || (x < 9 && y >= size - 8)) return true;
    if (version >= 7 && ((x >= size - 11 && y < 6) || (y >= size - 11 && x < 6))) return true;
    const centres = ALIGNMENT[version];
    return centres.some(cx => centres.some(cy => {
      const corner = (cx === 6 && cy === 6) || (cx === 6 && cy === size - 7) || (cx === size - 7 && cy === 6);
      return !corner && Math.abs(x - cx) <= 2 && Math.abs(y - cy) <= 2;
    }));
  };
  const flips = [(x: number, y: number) => (x + y) % 2, (_: number, y: number) => y % 2, (x: number) => x % 3, (x: number, y: number) => (x + y) % 3,
    (x: number, y: number) => (Math.floor(x / 3) + Math.floor(y / 2)) % 2, (x: number, y: number) => ((x * y) % 2) + ((x * y) % 3),
    (x: number, y: number) => (((x * y) % 2) + ((x * y) % 3)) % 2, (x: number, y: number) => (((x + y) % 2) + ((x * y) % 3)) % 2];
  const bits: number[] = [];
  for (let right = size - 1, up = true; right > 0; right -= 2, up = !up) {
    if (right === 6) right--;
    for (let step = 0; step < size; step++) for (const x of [right, right - 1]) {
      const y = up ? size - 1 - step : step;
      if (!fixed(x, y)) bits.push(Number(matrix[y][x]) ^ Number(flips[mask](x, y) === 0));
    }
  }
  const bytes = Array.from({ length: Math.floor(bits.length / 8) }, (_, index) => parseInt(bits.slice(index * 8, index * 8 + 8).join(''), 2));

  const [correction, count, capacity] = BLOCKS[version];
  const lengths = Array.from({ length: count }, (_, block) => Math.floor(capacity / count) + (block >= count - (capacity % count) ? 1 : 0));
  const blocks: number[][] = lengths.map(() => []);
  let at = 0;
  for (let place = 0; place < Math.max(...lengths); place++) lengths.forEach((length, block) => { if (place < length) blocks[block].push(bytes[at++]); });
  const corrections: number[][] = lengths.map(() => []);
  for (let place = 0; place < correction; place++) corrections.forEach(block => block.push(bytes[at++]));
  // what a reader uses to mend a dirty code is right for every block
  blocks.forEach((block, index) => expect(correctionOf(block, correction)).toEqual(corrections[index]));

  const stream = blocks.flat().map(byte => byte.toString(2).padStart(8, '0')).join('');
  expect(stream.slice(0, 4)).toBe('0100');
  const width = version < 10 ? 8 : 16;
  const length = parseInt(stream.slice(4, 4 + width), 2);
  return new TextDecoder().decode(Uint8Array.from({ length }, (_, index) => parseInt(stream.slice(4 + width + index * 8, 12 + width + index * 8), 2)));
}

describe('QR Code', () => {
  it('corrects errors as in the example of the standard', () => {
    const data = [0x10, 0x20, 0x0c, 0x56, 0x61, 0x80, 0xec, 0x11, 0xec, 0x11, 0xec, 0x11, 0xec, 0x11, 0xec, 0x11];
    expect(correctionOf(data, 10)).toEqual([0xa5, 0x24, 0xd4, 0xc1, 0xed, 0x36, 0xc7, 0x87, 0x2c, 0x55]);
  });

  it('writes the format and the version as in the examples of the standard', () => {
    expect(formatBits(5).toString(2).padStart(15, '0')).toBe('100000011001110');
    expect(versionBits(7)).toBe(0x07c94);
  });

  it.each([1, 14, 15, 26, 27, 42, 43, 58, 62, 63, 84, 85, 106, 107, 122, 123, 152, 153, 180, 181, 213])('is read back whole with %i bytes', length => {
    const text = 'https://damare.sipatonline.com/cadastro#7K2M9-QXD4T-RB8WH'.repeat(4).slice(0, length);
    const matrix = qrMatrix(text);
    expect(read(matrix)).toBe(text);
    // the three corners a phone looks for, and the square that is always dark
    for (const [x, y] of [[0, 0], [matrix.length - 7, 0], [0, matrix.length - 7]]) {
      expect(matrix[y].slice(x, x + 7)).toEqual(new Array(7).fill(true));
      expect(matrix[y + 3].slice(x, x + 7)).toEqual([true, false, true, true, true, false, true]);
    }
    expect(matrix[matrix.length - 8][8]).toBe(true);
  });

  it('keeps accents, and says when the text does not fit', () => {
    expect(read(qrMatrix('https://açúcar.exemplo.com.br/ç'))).toBe('https://açúcar.exemplo.com.br/ç');
    expect(() => qrMatrix('x'.repeat(214))).toThrow('longo demais');
  });

  it('draws every dark square once', () => {
    const matrix = qrMatrix('SIPAT');
    const area = [...qrPath(matrix).matchAll(/h(\d+)v1/g)].reduce((sum, [, width]) => sum + Number(width), 0);
    expect(area).toBe(matrix.flat().filter(Boolean).length);
  });
});
