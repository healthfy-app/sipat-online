import { useEffect, useState } from 'react';
import { getSignupWaiting } from '@/api';
import { signupChanged } from './signupText';

const EVERY = 20_000;

/** In the menu, beside "Autocadastro": how many people wait for someone of the company to let them in. */
export function SignupBadge() {
  const [count, setCount] = useState(0);
  useEffect(() => {
    let current = true;
    const load = () => getSignupWaiting().then(value => { if (current) setCount(value.waiting); }, () => undefined);
    const look = () => { if (!document.hidden) void load(); };
    void load();
    const timer = window.setInterval(look, EVERY);
    window.addEventListener(signupChanged, load);
    document.addEventListener('visibilitychange', look);
    return () => { current = false; window.clearInterval(timer); window.removeEventListener(signupChanged, load); document.removeEventListener('visibilitychange', look); };
  }, []);
  if (count === 0) return null;
  return (
    <span className="ml-auto inline-grid min-w-5.5 place-items-center rounded-full bg-signal px-1.5 py-1 text-[0.6875rem] leading-none font-bold tabular-nums text-[#3d2c00]">
      {count > 99 ? '99+' : count}<span className="sr-only"> esperando</span>
    </span>
  );
}
