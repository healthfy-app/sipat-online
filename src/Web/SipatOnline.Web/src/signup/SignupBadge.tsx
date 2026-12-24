import { useEffect, useState } from 'react';
import { getSignupWaiting } from '@/api';
import { signupChanged } from './signupText';
import { retryLater } from './useRetryLater';
import { pulsing, SAFETY_NET } from './useSignupPulse';

const EVERY = 20_000;

/** In the menu, beside "Autocadastro": how many people wait for someone of the company to let them in. */
export function SignupBadge() {
  const [count, setCount] = useState(0);
  useEffect(() => {
    let current = true;
    let asked = 0;
    let giveUp: (() => void) | undefined;
    const load = (): Promise<void> => {
      asked = Date.now();
      giveUp?.();
      return getSignupWaiting().then(value => { if (current) setCount(value.waiting); }, (failed: unknown) => {
        if (!current) return;
        giveUp?.();
        giveUp = retryLater(() => void load(), failed);
      });
    };
    const look = () => { if (!document.hidden) void load(); };
    // on the signup screen the pulse already says when to read; a second of slack for the timer's drift
    const round = () => { if (!pulsing() || Date.now() - asked >= SAFETY_NET - 1_000) look(); };
    void load();
    const timer = window.setInterval(round, EVERY);
    window.addEventListener(signupChanged, load);
    document.addEventListener('visibilitychange', look);
    return () => { current = false; giveUp?.(); window.clearInterval(timer); window.removeEventListener(signupChanged, load); document.removeEventListener('visibilitychange', look); };
  }, []);
  if (count === 0) return null;
  return (
    <span className="ml-auto inline-grid min-w-5.5 place-items-center rounded-full bg-signal px-1.5 py-1 text-[0.6875rem] leading-none font-bold tabular-nums text-on-signal">
      {count > 99 ? '99+' : count}<span className="sr-only"> esperando</span>
    </span>
  );
}
