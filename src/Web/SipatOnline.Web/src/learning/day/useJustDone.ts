import { useState } from 'react';

/**
 * True once `done` turns true while the same thing (`key`: a video, a day) is on the screen: it was finished now, in
 * this visit, and not before the page showed it. Going to another one starts again from what that one already is.
 */
export function useJustDone(key: string, done: boolean): boolean {
  const [seen, setSeen] = useState({ key, done });
  if (seen.key !== key) {
    setSeen({ key, done });
    return false;
  }
  return done && !seen.done;
}
