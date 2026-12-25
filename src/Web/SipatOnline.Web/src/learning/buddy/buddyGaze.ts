import type { Object3D } from 'three';

/**
 * Where the character looks. On a computer the head follows the pointer and the body turns a little after it; a finger,
 * or the pointer held down, turns the whole character around, to see it from behind.
 */

/** how many pixels it takes for a touch to be a turn, and no longer a tap */
const slack = 6;

export function createBuddyGaze(canvas: HTMLCanvasElement, { calm, onTap, onTurn }: { calm: boolean; onTap: () => void; onTurn: () => void }) {
  let rest = 0;
  let lookYaw = 0, lookHead = 0;
  let headTurn = 0, headApplied = 0;
  let turned = 0;
  let held: { x: number; from: number; moved: boolean } | null = null;

  const look = (event: PointerEvent) => {
    if (held) {
      const far = event.clientX - held.x;
      held.moved ||= Math.abs(far) > slack;
      if (held.moved) { turned = held.from + (far / Math.max(160, canvas.clientWidth)) * Math.PI * 1.6; lookHead = 0; onTurn(); }
      return;
    }
    if (calm || event.pointerType !== 'mouse') return;
    const bounds = canvas.getBoundingClientRect();
    const across = (event.clientX - (bounds.left + bounds.width / 2)) / 500;
    lookYaw = Math.max(-0.35, Math.min(0.35, across * 0.45));
    lookHead = Math.max(-0.55, Math.min(0.55, across * 0.7));
  };
  const hold = (event: PointerEvent) => {
    if (event.button !== 0) return;
    held = { x: event.clientX, from: turned, moved: false };
    canvas.setPointerCapture?.(event.pointerId);
  };
  const letGo = () => {
    if (held && !held.moved) onTap();
    held = null;
  };
  const drop = () => { held = null; };
  window.addEventListener('pointermove', look, { passive: true });
  canvas.addEventListener('pointerdown', hold);
  canvas.addEventListener('pointerup', letGo);
  canvas.addEventListener('pointercancel', drop);

  return {
    /** where the body turns to; turned by hand, it stays as it was left */
    get yaw() { return rest + turned + (turned || held ? 0 : lookYaw); },
    get held() { return !!held?.moved; },
    /** The side it shows from now on, in degrees; what was turned by hand is undone. */
    face(degrees: number) { rest = (degrees * Math.PI) / 180; turned = 0; },
    /**
     * The animation only rewrites a bone when its value changes, so the turn given to the head last frame is taken back
     * before it runs: added again on top of it, the head would keep turning until it faced backwards.
     */
    release(head: Object3D) { head.rotation.y -= headApplied; },
    /** the head goes first, on top of whatever the animation is doing */
    turn(head: Object3D, elapsed: number) {
      headTurn += ((turned ? 0 : lookHead) - headTurn) * Math.min(1, elapsed * 6);
      head.rotation.y += headTurn;
      headApplied = headTurn;
    },
    dispose() {
      window.removeEventListener('pointermove', look);
      canvas.removeEventListener('pointerdown', hold);
      canvas.removeEventListener('pointerup', letGo);
      canvas.removeEventListener('pointercancel', drop);
    },
  };
}
