import type { PerspectiveCamera } from 'three';
import { height } from '../body/measures';

/** Where the camera of the stage stands. */

/** the whole character on its platform; or the face, for who is choosing one */
export type Framing = 'body' | 'face';

interface Place { /** how high it looks */ at: number; away: number; /** how much it looks down */ down: number }

/**
 * Where the camera stands for a box of this shape (its width over its height). The whole body has room above the head,
 * for the jump, and its platform fits in any box; the face has room for the tallest hair.
 */
function placeFor(framing: Framing, shape: number, fov: number): Place {
  const half = Math.tan((fov * Math.PI) / 360);
  const fit = (tall: number, wide: number) => Math.max(tall, wide / shape) / (2 * half);
  if (framing === 'face') return { at: height * 0.71, away: fit(height * 0.7, height * 0.66), down: 0.02 };
  return { at: height * 0.42, away: fit(height * 1.63, 2.42), down: 0.124 };
}

/** The camera, and its way from one framing to the other. */
export function createAim(camera: PerspectiveCamera) {
  let framing: Framing = 'body', shape = 1;
  let place = placeFor(framing, shape, camera.fov), goal = place;
  const stand = () => {
    camera.position.set(0, place.at + place.away * place.down, place.away);
    camera.lookAt(0, place.at, 0);
    camera.updateMatrixWorld();
  };
  return {
    fit(box: number) {
      camera.aspect = shape = box;
      camera.updateProjectionMatrix();
      place = goal = placeFor(framing, shape, camera.fov);
      stand();
    },
    /** `atOnce` for a character that stands still */
    frame(next: Framing, atOnce: boolean) {
      framing = next;
      goal = placeFor(framing, shape, camera.fov);
      if (atOnce) { place = goal; stand(); }
    },
    advance(elapsed: number) {
      const far = { at: goal.at - place.at, away: goal.away - place.away, down: goal.down - place.down };
      if (Math.abs(far.at) + Math.abs(far.away) + Math.abs(far.down) < 0.0005) return;
      const step = 1 - Math.exp(-elapsed * 7);
      place = { at: place.at + far.at * step, away: place.away + far.away * step, down: place.down + far.down * step };
      stand();
    },
  };
}
