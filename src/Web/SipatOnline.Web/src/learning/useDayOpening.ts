import { useEffect, useRef } from 'react';
import type { LearningTrackCard } from '@/api';
import { todayInBrasilia } from '@/trainings/dayOpening';
import { isClosed } from './learningHelpers';

const lookEvery = 60_000;
// a device whose clock runs ahead of the server's asks again, without insisting
const askAgainAfter = 2 * 60_000;
// at midnight thousands of phones are on the page: each waits a moment of its own before asking, so they do not all
// reach the server in the same second
const spreadUpTo = 10_000;

/**
 * Calls `onOpen` once the date of a closed day comes: at midnight in Brasília with the page in sight (a few seconds
 * apart from the other phones), or when it is looked at again (a phone left on it overnight: at once). The server says
 * whether the day really opened.
 */
export function useDayOpening(tracks: readonly LearningTrackCard[], onOpen: () => void) {
  const next = tracks.filter(isClosed).map(track => track.opensOn!).sort()[0] ?? null;
  const latest = useRef(onOpen);
  latest.current = onOpen;
  useEffect(() => {
    if (!next) return;
    let asked = -Infinity;
    let waiting: number | undefined;
    const look = (spread: boolean) => {
      if (document.visibilityState !== 'visible' || next > todayInBrasilia() || Date.now() - asked < askAgainAfter) return;
      asked = Date.now();
      window.clearTimeout(waiting);
      if (spread) waiting = window.setTimeout(() => latest.current(), Math.random() * spreadUpTo);
      else latest.current();
    };
    const onTime = () => look(true);
    const onSight = () => look(false);
    const timer = window.setInterval(onTime, lookEvery);
    document.addEventListener('visibilitychange', onSight);
    return () => {
      window.clearInterval(timer);
      window.clearTimeout(waiting);
      document.removeEventListener('visibilitychange', onSight);
    };
  }, [next]);
}
