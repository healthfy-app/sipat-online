import { useCallback, useEffect, useState } from 'react';
import { getSignupDesk, type SignupDesk } from '@/api';
import { say, signupChanged } from '@/signup/signupText';
import { useRetryLater } from '@/signup/useRetryLater';
import { SAFETY_NET, useSignupPulse } from './useSignupPulse';

/** The numbers, the links and the door of the signup, kept up to date while the page is open. */
export function useSignupDesk() {
  const [desk, setDesk] = useState<SignupDesk | null>(null);
  const [error, setError] = useState('');

  const retry = useRetryLater();
  const load = useCallback(async function read(): Promise<void> {
    retry.cancel();
    try { setDesk(await getSignupDesk()); setError(''); } catch (failed) {
      setError(say(failed));
      // the pulse does not tell twice about the same change
      retry.again(() => void read(), failed);
    }
  }, [retry]);
  useEffect(() => { void load(); }, [load]);
  // the numbers follow what is decided here and who signs up meanwhile
  useSignupPulse();
  useEffect(() => {
    const refresh = () => void load();
    const timer = window.setInterval(() => { if (!document.hidden) refresh(); }, SAFETY_NET);
    window.addEventListener(signupChanged, refresh);
    return () => { window.clearInterval(timer); window.removeEventListener(signupChanged, refresh); };
  }, [load]);

  return { desk, error, load };
}
