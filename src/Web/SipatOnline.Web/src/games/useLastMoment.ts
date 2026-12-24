import { useCallback, useEffect, useRef } from 'react';

/**
 * What is done a moment later, for the last move to be seen. Closing the game in that moment does not lose it: it is done
 * right away.
 */
export function useLastMoment() {
  const waiting = useRef<{ timer: number; act: () => void } | null>(null);
  useEffect(() => () => {
    const left = waiting.current;
    waiting.current = null;
    if (!left) return;
    window.clearTimeout(left.timer);
    left.act();
  }, []);
  return useCallback((act: () => void, delay: number) => {
    waiting.current = { act, timer: window.setTimeout(() => { waiting.current = null; act(); }, delay) };
  }, []);
}
