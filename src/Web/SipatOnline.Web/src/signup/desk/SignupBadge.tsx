import { useEffect, useState } from 'react';
import { getSignupWaiting } from '@/api';
import { MenuCount } from '@/shell/MenuCount';
import { signupChanged } from '@/signup/signupText';
import { retryLater } from '@/signup/useRetryLater';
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
  return <MenuCount count={count} what="esperando" />;
}
