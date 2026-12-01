import { useEffect, useRef } from 'react';
import type { LearningTrackCard } from '@/api';
import { todayInBrasilia } from '@/trainings/dayOpening';
import { isClosed } from './learningHelpers';

const lookEvery = 60_000;
// a device whose clock runs ahead of the server's asks again, without insisting
const askAgainAfter = 2 * 60_000;

/**
 * Calls `onOpen` once the date of a closed day comes: at midnight in Brasília with the page in sight, or when it is
 * looked at again (a phone left on it overnight). The server says whether the day really opened.
 */
export function useDayOpening(tracks: readonly LearningTrackCard[], onOpen: () => void) {
  const next = tracks.filter(isClosed).map(track => track.opensOn!).sort()[0] ?? null;
  const latest = useRef(onOpen);
  latest.current = onOpen;
  useEffect(() => {
    if (!next) return;
    let asked = -Infinity;
    const look = () => {
      if (document.visibilityState !== 'visible' || next > todayInBrasilia() || Date.now() - asked < askAgainAfter) return;
      asked = Date.now();
      latest.current();
    };
    const timer = window.setInterval(look, lookEvery);
    document.addEventListener('visibilitychange', look);
    return () => {
      window.clearInterval(timer);
      document.removeEventListener('visibilitychange', look);
    };
  }, [next]);
}
