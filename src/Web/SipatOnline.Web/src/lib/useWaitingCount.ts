import { useEffect, useState } from 'react';

/**
 * How many wait somewhere, kept up to date: read at the start, `every` so many milliseconds while the tab is on screen, when the
 * tab comes back, and when a screen says by the event `changed` that it has just dealt with one. A reading that fails keeps the
 * last number.
 */
export function useWaitingCount(read: () => Promise<number>, changed: string, every: number): number {
  const [count, setCount] = useState(0);
  useEffect(() => {
    let current = true;
    const load = () => read().then(value => { if (current) setCount(value); }, () => undefined);
    const look = () => { if (!document.hidden) void load(); };
    void load();
    const timer = window.setInterval(look, every);
    window.addEventListener(changed, load);
    document.addEventListener('visibilitychange', look);
    return () => { current = false; window.clearInterval(timer); window.removeEventListener(changed, load); document.removeEventListener('visibilitychange', look); };
  }, [read, changed, every]);
  return count;
}
