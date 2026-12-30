import type { Point } from '../gameKit';

/** A hand that cuts crosses the picture more than this many times a second; one that only moves about does not. */
const fast = 1.3;
/** A fast hand is a blur, and the camera may lose it halfway: seen again this soon, in milliseconds, it is the same cut. */
const blur = 340;

/** Tells a hand that cuts the air from one that only moves about: gives back the stretch it has just cut, or null. */
export function createSwing() {
  let last: Point & { now: number } | null = null;
  return (finger: Point, now: number): [Point, Point] | null => {
    const from = last;
    last = { ...finger, now };
    if (!from || now - from.now > blur) return null;
    const speed = Math.hypot(finger.x - from.x, finger.y - from.y) / (Math.max(1, now - from.now) / 1000);
    return speed > fast ? [from, finger] : null;
  };
}
