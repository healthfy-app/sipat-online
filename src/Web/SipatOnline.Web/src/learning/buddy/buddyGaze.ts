import type { Object3D } from 'three';
import { restYaw } from './buddyStage';

/** On a computer the head follows the pointer and the body turns a little after it. */
export function createBuddyGaze(canvas: HTMLCanvasElement, calm: boolean) {
  let lookYaw = restYaw;
  let lookHead = 0;
  let followFrom = 0;
  let headTurn = 0;
  let headApplied = 0;
  const look = (event: PointerEvent) => {
    if (calm || event.pointerType !== 'mouse' || performance.now() < followFrom) return;
    const bounds = canvas.getBoundingClientRect();
    const across = (event.clientX - (bounds.left + bounds.width / 2)) / 500;
    lookYaw = Math.max(-0.35, Math.min(0.35, across * 0.45));
    lookHead = Math.max(-0.55, Math.min(0.55, across * 0.7));
  };
  window.addEventListener('pointermove', look, { passive: true });

  return {
    /** where the body turns to */
    get yaw() { return lookYaw; },
    followAfter(time: number) { followFrom = time; },
    /**
     * The animation only rewrites a bone when its value changes, so the turn given to the head last frame is taken back
     * before it runs: added again on top of it, the head would keep turning until it faced backwards.
     */
    release(head: Object3D | null) { if (head) head.rotation.y -= headApplied; },
    /** the head goes first, on top of whatever the animation is doing */
    turn(head: Object3D | null, elapsed: number) {
      if (!head) return;
      headTurn += (lookHead - headTurn) * Math.min(1, elapsed * 6);
      head.rotation.y += headTurn;
      headApplied = headTurn;
    },
    dispose() { window.removeEventListener('pointermove', look); },
  };
}
