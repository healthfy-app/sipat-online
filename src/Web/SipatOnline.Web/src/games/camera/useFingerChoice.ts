import { useEffect, useRef, useState } from 'react';
import { useMotionValue } from 'motion/react';
import type { CameraSession } from './readings';
import { createHold } from './steady';
import { useReadings } from './useCamera';

/** For how long the same fingers are shown, in milliseconds. */
export const fingersHeldFor = 900;

/** The alternative meant by so many fingers up, of those there are; an open hand is also a loose four. */
function alternativeOf(up: number, alternatives: number) {
  const shown = up === 5 && alternatives === 4 ? 4 : up;
  return shown > 0 && shown <= alternatives ? shown - 1 : null;
}

/**
 * Choosing an alternative by showing as many fingers as its number. `place` is the one being shown and `fill` how much of
 * the time has gone by, from 0 to 1. After a new `turn` the fingers have to change before they count: `old` says that the
 * ones up now are still those of the last answer.
 */
export function useFingerChoice(camera: CameraSession | null, alternatives: number, turn: number, onChoose: (place: number) => void) {
  const [place, setPlace] = useState<number | null>(null);
  const [old, setOld] = useState(false);
  const fill = useMotionValue(0);
  const hold = useRef(createHold<number>(fingersHeldFor, 250));
  useEffect(() => { hold.current.spend(); }, [turn]);
  useReadings(camera, (reading, now) => {
    const shown = reading?.kind === 'hand' ? alternativeOf(reading.up, alternatives) : null;
    const next = hold.current.push(shown, now);
    fill.set(next.fill); setPlace(next.done ? null : next.choice); setOld(shown !== null && next.choice === null);
    if (next.done && next.choice !== null) onChoose(next.choice);
  });
  return { place, fill, old };
}
