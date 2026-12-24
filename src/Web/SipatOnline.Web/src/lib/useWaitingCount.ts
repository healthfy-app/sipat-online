import { useCallback, useEffect, useRef, useState } from 'react';
import { useWhileSeen } from './useWhileSeen';

/**
 * How many wait somewhere, kept up to date: read at the start, `every` so many milliseconds while the tab is on screen, when the
 * tab comes back, and when a screen says by the event `changed` that it has just dealt with one. A reading that fails keeps the
 * last number, and the answer to the last reading is the one that counts.
 */
export function useWaitingCount(read: () => Promise<number>, changed: string, every: number): number {
  const [count, setCount] = useState(0);
  const asked = useRef(0);
  const load = useCallback(() => {
    const turn = ++asked.current;
    read().then(value => { if (turn === asked.current) setCount(value); }, () => undefined);
  }, [read]);
  useEffect(() => {
    load();
    window.addEventListener(changed, load);
    return () => window.removeEventListener(changed, load);
  }, [load, changed]);
  useWhileSeen(load, every);
  return count;
}
