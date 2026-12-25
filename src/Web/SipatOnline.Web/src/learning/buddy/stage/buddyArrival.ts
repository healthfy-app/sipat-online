import type { Group } from 'three';
import type { createBuddyActor } from './buddyActor';

/**
 * Arriving: it falls onto the platform, lands, and only then does what was asked of it. What is asked before the
 * character has loaded happens as soon as it arrives.
 */

const dropHeight = 2.7;
const dropTime = 430;

export function createBuddyArrival(stand: Group, actor: ReturnType<typeof createBuddyActor>) {
  let pending: (() => void) | null = null;
  let landing = false;
  let settled = false;
  let arrived = 0;
  let landedAt = 0;
  let squash = 1;
  let give = 0;

  const settle = () => {
    settled = true;
    if (pending) { pending(); pending = null; }
  };

  return {
    get settled() { return settled; },
    whenSettled(act: () => void) { if (settled) act(); else pending = act; },
    settle,
    /** it arrives falling onto the platform, instead of showing up out of nothing */
    drop() {
      stand.position.y = dropHeight;
      landing = true;
      arrived = performance.now();
    },
    advance(now: number, step: number) {
      if (landing) {
        // the fall speeds up; on touching the platform it bends the knees and the body gives a little
        const t = (now - arrived) / dropTime;
        stand.position.y = t < 1 ? dropHeight * (1 - t * t) : 0;
        if (t >= 1) { landing = false; landedAt = now; give = -2.4; actor.play('Jump_Land', 1); }
      } else if (!settled && now > landedAt + 420) {
        actor.fidgetAt(now + 7000);
        settle();
      }
      give += (-210 * (squash - 1) - 13 * give) * step;
      squash += give * step;
      stand.scale.set(1 / Math.sqrt(squash), squash, 1 / Math.sqrt(squash));
    },
  };
}
