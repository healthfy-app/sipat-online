import { describe, expect, it } from 'vitest';
import { halvesOf, strokeOver } from './cutting';

const card = { width: 300, height: 150 };

describe('a stroke over a card', () => {
  it('counts only the part that is over it', () => {
    expect(strokeOver(card, { x: -100, y: 75 }, { x: 400, y: 75 })).toEqual([{ x: 0, y: 75 }, { x: 300, y: 75 }]);
    expect(strokeOver(card, { x: 100, y: 50 }, { x: 200, y: 100 })).toEqual([{ x: 100, y: 50 }, { x: 200, y: 100 }]);
  });

  it('is none when it goes past it', () => {
    expect(strokeOver(card, { x: -100, y: 10 }, { x: -20, y: 90 })).toBeNull();
    expect(strokeOver(card, { x: 0, y: -40 }, { x: 300, y: -40 })).toBeNull();
    expect(strokeOver(card, { x: -60, y: 100 }, { x: 60, y: 260 })).toBeNull();
  });

  it('cuts it in two halves that make the whole card again', () => {
    for (const [from, to] of [[{ x: 0, y: 75 }, { x: 300, y: 75 }], [{ x: 20, y: 0 }, { x: 260, y: 150 }], [{ x: 290, y: 0 }, { x: 300, y: 20 }], [{ x: 150, y: 150 }, { x: 150, y: 0 }]]) {
      const areas = halvesOf(card, from, to).shapes.map(areaOf);
      expect(areas[0] + areas[1]).toBeCloseTo(300 * 150, -1.5);
      // both of them worth seeing, even when only a corner was cut
      expect(Math.min(...areas)).toBeGreaterThan(300 * 150 * 0.12);
    }
  });
});

/** The area of a `polygon(…)`. */
function areaOf(shape: string) {
  const points = [...shape.matchAll(/([\d.-]+)px ([\d.-]+)px/g)].map(([, x, y]) => [Number(x), Number(y)]);
  return Math.abs(points.reduce((sum, [x, y], place) => { const [nextX, nextY] = points[(place + 1) % points.length]; return sum + x * nextY - nextX * y; }, 0)) / 2;
}
