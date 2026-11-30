import { useEffect } from 'react';
import { getSignupWaiting } from '@/api';
import { signupChanged } from './signupText';

/** Often enough for who signs up to appear while the person who lets in is looking at the screen. */
const EVERY = 3_000;

/**
 * Keeps the signup screens up to date by themselves: a light question every few seconds, and at once when the page comes
 * back to the eyes (another tab, another window over it). Only when the answer changes is everything read again, by
 * whoever listens to `signupChanged`: the numbers, the queue and the one in the menu.
 */
export function useSignupPulse(): void {
  useEffect(() => {
    let turn = 0;
    let timer = 0;
    let known: string | null = null;
    const ask = async () => {
      const mine = ++turn;
      window.clearTimeout(timer);
      if (!document.hidden) {
        try {
          const { waiting, latest } = await getSignupWaiting();
          if (mine !== turn) return;
          const now = `${waiting} ${latest ?? ''}`;
          if (known !== null && known !== now) window.dispatchEvent(new Event(signupChanged));
          known = now;
        } catch { /* no connection: the next one */ }
      }
      if (mine === turn) timer = window.setTimeout(() => void ask(), EVERY);
    };
    const back = () => { if (!document.hidden) void ask(); };
    void ask();
    document.addEventListener('visibilitychange', back);
    window.addEventListener('focus', back);
    return () => {
      turn = -1;
      window.clearTimeout(timer);
      document.removeEventListener('visibilitychange', back);
      window.removeEventListener('focus', back);
    };
  }, []);
}
