import { useSyncExternalStore } from 'react';
import { nextChange, seasonAsked, seasonAt } from './calendar';

/** A timer counts at most 24 days, and a computer that sleeps loses count: it is looked at again this often. */
const longestWait = 6 * 60 * 60 * 1000;

/** What the address asked for when the page opened: it holds while the person goes from page to page. */
const asked = seasonAsked(window.location.search);
const seasonNow = () => (asked === undefined ? seasonAt(new Date()) : asked);

let current = seasonNow();
let timer = 0;
const listeners = new Set<() => void>();

function look() {
  const next = seasonNow();
  if (next !== current) {
    current = next;
    listeners.forEach(tell => tell());
  }
  window.clearTimeout(timer);
  const now = new Date();
  timer = window.setTimeout(look, Math.min(nextChange(now).getTime() - now.getTime(), longestWait));
}

function subscribe(listener: () => void) {
  listeners.add(listener);
  if (listeners.size === 1) {
    look();
    document.addEventListener('visibilitychange', look);
  }
  return () => {
    listeners.delete(listener);
    if (listeners.size > 0) return;
    window.clearTimeout(timer);
    document.removeEventListener('visibilitychange', look);
  };
}

/** The season that is on, known from the first drawing of the page; it changes by itself when the date does. */
export const useSeason = () => useSyncExternalStore(subscribe, () => current);
