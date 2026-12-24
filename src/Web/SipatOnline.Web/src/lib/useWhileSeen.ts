import { useEffect, useEffectEvent } from 'react';

/**
 * Does `work` every `every` milliseconds while the tab is on screen, and at once when somebody comes back to it: what changes
 * on the server shows up by itself, and a tab nobody looks at asks for nothing. Null: there is nothing to follow now.
 */
export function useWhileSeen(work: () => unknown, every: number | null) {
  const look = useEffectEvent(() => { if (!document.hidden) void work(); });
  useEffect(() => {
    if (every === null) return undefined;
    const onTime = () => look();
    const timer = window.setInterval(onTime, every);
    document.addEventListener('visibilitychange', onTime);
    return () => { window.clearInterval(timer); document.removeEventListener('visibilitychange', onTime); };
  }, [every]);
}
