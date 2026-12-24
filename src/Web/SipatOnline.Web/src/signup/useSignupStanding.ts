import { useCallback, useEffect, useEffectEvent, useState } from 'react';
import { ApiError, getSignupStatus, type SignupReceipt, type SignupStanding } from '@/api';

/** How long until the waiting screen asks again: often at first, when someone is probably looking at it, then less. */
const pause = (since: number) => (since < 60_000 ? 4_000 : since < 600_000 ? 8_000 : 20_000);

/** How the request stands, asked again by itself while it is undecided. */
export function useSignupStanding(receipt: string, onStartOver: () => void) {
  const [answer, setAnswer] = useState<SignupReceipt | null>(null);
  const standing: SignupStanding = answer?.status ?? 'pending';
  const settled = answer !== null && answer.status !== 'pending';

  const ask = useCallback(async () => {
    const now = await getSignupStatus(receipt);
    setAnswer(now);
    return now;
  }, [receipt]);

  // asks while it is undecided; what it does with the answer does not restart it
  const startOver = useEffectEvent(onStartOver);
  useEffect(() => {
    if (settled) return;
    let timer = 0;
    let over = false;
    const start = Date.now();
    const next = () => { timer = window.setTimeout(() => void look(), pause(Date.now() - start)); };
    const look = async () => {
      window.clearTimeout(timer);
      if (document.visibilityState === 'hidden') { next(); return; }
      try { await ask(); } catch (error) {
        // the request is of nobody here any more (it waited too long): the form again
        if (error instanceof ApiError && error.status === 404 && !over) { startOver(); return; }
      }
      if (!over) next();
    };
    const seen = () => { if (document.visibilityState === 'visible') void look(); };
    void look();
    document.addEventListener('visibilitychange', seen);
    return () => { over = true; window.clearTimeout(timer); document.removeEventListener('visibilitychange', seen); };
  }, [ask, settled]);

  return { answer, standing, ask };
}
