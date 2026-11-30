import { useEffect, useState } from 'react';
import { getSupportAttention } from '@/api';

/** Said by whatever changes what waits for the operation, so the number in the menu follows without a reload. */
export const supportChanged = 'sipat:support-changed';
const EVERY = 60_000;

/** In the operation's menu, beside "Chat": how many companies wait for an answer of the support. */
export function SupportBadge() {
  const [count, setCount] = useState(0);
  useEffect(() => {
    let current = true;
    const load = () => getSupportAttention().then(value => { if (current) setCount(value.waiting); }, () => undefined);
    const look = () => { if (!document.hidden) void load(); };
    void load();
    const timer = window.setInterval(look, EVERY);
    window.addEventListener(supportChanged, load);
    document.addEventListener('visibilitychange', look);
    return () => { current = false; window.clearInterval(timer); window.removeEventListener(supportChanged, load); document.removeEventListener('visibilitychange', look); };
  }, []);
  if (count === 0) return null;
  return (
    <span className="ml-auto inline-grid min-w-5.5 place-items-center rounded-full bg-signal px-1.5 py-1 text-[0.6875rem] leading-none font-bold tabular-nums text-[#3d2c00]">
      {count > 99 ? '99+' : count}<span className="sr-only"> esperando suporte</span>
    </span>
  );
}
