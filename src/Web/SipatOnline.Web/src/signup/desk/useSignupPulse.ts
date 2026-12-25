import { useEffect } from 'react';
import { getSignupWaiting } from '@/api';
import { signupChanged } from '@/signup/signupText';

/** Often enough for who signs up to appear while the person who lets in is looking at the screen. */
const EVERY = 3_000;
/** While the pulse runs, the slower rounds are only a safety net, this far apart. */
export const SAFETY_NET = 60_000;

let running = 0;
/** Whether a screen with the pulse is open: it already says when something changed. */
export const pulsing = () => running > 0;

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
    running += 1;
    void ask();
    document.addEventListener('visibilitychange', back);
    window.addEventListener('focus', back);
    return () => {
      running -= 1;
      turn = -1;
      window.clearTimeout(timer);
      document.removeEventListener('visibilitychange', back);
      window.removeEventListener('focus', back);
    };
  }, []);
}
