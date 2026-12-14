import { useEffect, useState } from 'react';
import { getEntriesWaiting } from '@/api';
import { entriesChanged } from './entryStatus';

const EVERY = 30_000;

/** In the operation's menu, beside "Pendentes": how many companies wait for it to let them in. */
export function EntriesBadge() {
  const [count, setCount] = useState(0);
  useEffect(() => {
    let current = true;
    const load = () => getEntriesWaiting().then(value => { if (current) setCount(value.waiting); }, () => undefined);
    const look = () => { if (!document.hidden) void load(); };
    void load();
    const timer = window.setInterval(look, EVERY);
    window.addEventListener(entriesChanged, load);
    document.addEventListener('visibilitychange', look);
    return () => { current = false; window.clearInterval(timer); window.removeEventListener(entriesChanged, load); document.removeEventListener('visibilitychange', look); };
  }, []);
  if (count === 0) return null;
  return (
    <span className="ml-auto inline-grid min-w-5.5 place-items-center rounded-full bg-signal px-1.5 py-1 text-[0.6875rem] leading-none font-bold tabular-nums text-[#3d2c00]">
      {count > 99 ? '99+' : count}<span className="sr-only"> esperando a entrada</span>
    </span>
  );
}
