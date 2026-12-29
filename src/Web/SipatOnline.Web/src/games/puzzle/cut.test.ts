import { describe, expect, it } from 'vitest';
import { cutPicture, drawLines, pieceOutline } from './cut';

/** The points of an outline, from the corner of the picture. */
function pointsOf(columns: number, ratio: number) {
  const cut = cutPicture(columns, ratio, drawLines(columns ** 2));
  return cut.right.map((_, piece) => {
    const numbers = pieceOutline(cut, piece).match(/-?\d+(\.\d+)?/g)!.map(Number);
    const corner = [piece % columns * cut.width, Math.floor(piece / columns) * cut.height];
    return new Set(numbers.flatMap((value, place) => place % 2 ? [] : [`${(value + corner[0]).toFixed(0)} ${(numbers[place + 1] + corner[1]).toFixed(0)}`]));
  });
}

describe('the cut of a picture', () => {
  it.each([[2, 1], [3, 1.5], [4, 2]])('%i columns, ratio %d: a piece and its neighbour share the same line', (columns, ratio) => {
    const pieces = pointsOf(columns, ratio);
    const shared = (one: number, other: number) => [...pieces[one]].filter(point => pieces[other].has(point)).length;
    pieces.forEach((_, piece) => {
      // the sixteen points of a line with its tab: nothing between them, nothing over
      if (piece % columns < columns - 1) expect(shared(piece, piece + 1)).toBe(16);
      if (piece + columns < pieces.length) expect(shared(piece, piece + columns)).toBe(16);
    });
  });
});
