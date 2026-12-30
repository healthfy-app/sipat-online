import { describe, expect, it } from 'vitest';
import type { Point } from '../../gameKit';
import { readFace, readHand } from './read';

/** The two eyes of a head leaning `tilt` radians to the person's right, in a picture that is not a mirror. */
function face(tilt: number, aspect: number) {
  const points: Point[] = Array.from({ length: 478 }, () => ({ x: 0.5, y: 0.5 }));
  points[33] = { x: 0.5 - 0.1 * Math.cos(tilt) / aspect, y: 0.5 + 0.1 * Math.sin(tilt) };
  points[263] = { x: 0.5 + 0.1 * Math.cos(tilt) / aspect, y: 0.5 - 0.1 * Math.sin(tilt) };
  return points;
}

/** A hand seen from the front, with these fingers up: thumb, index, middle, ring, little. */
function hand(...up: boolean[]) {
  const points: Point[] = [{ x: 0.5, y: 0.9 }];
  up.forEach((stretched, finger) => {
    const x = 0.38 + finger * 0.06;
    if (finger === 0) for (const reach of [0, 1, 2, 3]) points.push({ x: stretched ? 0.42 - reach * 0.07 : 0.42 + reach * 0.03, y: 0.8 - reach * 0.04 });
    else for (const [reach, folded] of [[0, 0], [1, 1], [2, 0.7], [3, 0.2]]) points.push({ x, y: 0.6 - (stretched ? reach : folded) * 0.1 });
  });
  return points;
}

describe('what the camera reads', () => {
  it('is how far the head leans, to the side the person leans it, in any shape of picture', () => {
    for (const aspect of [4 / 3, 3 / 4]) {
      for (const tilt of [-0.5, -0.1, 0, 0.3]) expect(readFace(face(tilt, aspect), aspect)?.tilt).toBeCloseTo(tilt, 5);
    }
    expect(readFace(undefined, 1)).toBeNull();
  });

  it('is how many fingers are up, with the thumb only in an open hand', () => {
    const shown = (...up: boolean[]) => readHand(hand(...up), 1)?.up;
    expect(shown(false, false, false, false, false)).toBe(0);
    expect(shown(false, true, false, false, false)).toBe(1);
    expect(shown(true, true, false, false, false)).toBe(1);
    expect(shown(false, true, true, false, false)).toBe(2);
    expect(shown(true, true, true, true, false)).toBe(3);
    expect(shown(false, true, true, true, true)).toBe(4);
    expect(shown(true, true, true, true, true)).toBe(5);
    expect(readHand([], 1)).toBeNull();
  });

  it('is where the finger is for the person, who sees a mirror', () => {
    const points = hand(false, true, false, false, false);
    expect(readHand(points, 1)?.finger).toEqual({ x: 1 - points[6].x, y: points[6].y });
  });
});
