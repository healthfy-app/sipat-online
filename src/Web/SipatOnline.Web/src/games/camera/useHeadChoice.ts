import { useEffect, useRef } from 'react';
import { useMotionValue } from 'motion/react';
import type { CameraSession } from './readings';
import { createHold, createSmoother } from './steady';
import { useReadings } from './useCamera';

export type Side = 'left' | 'right';
/** How far the head leans to choose a side, in radians (15 degrees), and how much of it is enough to go on choosing. */
export const chooseAt = 0.26;
const letGo = 0.7;
/** For how long the head is held there, in milliseconds. */
const holdFor = 600;
/** Nobody holds the head, or the phone, quite straight: up to here, in radians, it is learnt as the middle, little by little. */
const crooked = { most: 0.2, learning: 0.02 };

/**
 * Choosing by leaning the head to a side. `pull` says how far it leans, from -1 (left) to 1 (right), and `held` how much
 * of the time to choose has gone by, with the same signs. A new `turn` asks for the head back to the middle first.
 */
export function useHeadChoice(camera: CameraSession | null, turn: number, onChoose: (side: Side) => void) {
  const pull = useMotionValue(0);
  const held = useMotionValue(0);
  const head = useRef({ smooth: createSmoother(), hold: createHold<Side>(holdFor), middle: 0, side: null as Side | null });
  useEffect(() => { head.current.hold.spend(); }, [turn]);
  useReadings(camera, (reading, now) => {
    const is = head.current;
    if (reading?.kind === 'face') {
      const tilt = is.smooth(reading.tilt, now);
      const lean = (tilt - is.middle) / chooseAt;
      if (Math.abs(lean) < 0.5) is.middle = Math.max(-crooked.most, Math.min(crooked.most, is.middle + (tilt - is.middle) * crooked.learning));
      pull.set(Math.max(-1, Math.min(1, lean)));
      const leaning: Side = lean > 0 ? 'right' : 'left';
      if (Math.abs(lean) >= 1) is.side = leaning;
      else if (Math.abs(lean) < letGo || is.side !== leaning) is.side = null;
    }
    const next = is.hold.push(reading ? is.side : null, now);
    held.set(next.choice === 'left' ? -next.fill : next.fill);
    if (next.done && next.choice) onChoose(next.choice);
  });
  return { pull, held };
}
