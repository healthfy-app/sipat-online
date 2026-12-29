import { useCallback, useEffect, useState } from 'react';
import { getErrorMessage } from './errorMessage';
import { latestOnly } from './latestOnly';
import { useResetOn } from './useResetOn';

/** How many answers are kept; past that, the one asked for longest ago leaves. */
const room = 48;

/** The answers kept with one more, as the newest of them. */
function withOneMore<Answer>(kept: ReadonlyMap<string, Answer>, key: string, answer: Answer): ReadonlyMap<string, Answer> {
  const next = new Map(kept);
  next.delete(key);
  next.set(key, answer);
  for (const oldest of next.keys()) {
    if (next.size <= room) break;
    next.delete(oldest);
  }
  return next;
}

/**
 * What a screen reads again and again as the person moves through it: a day, the next one, the first again. Each answer
 * is kept under the `key` of its question. What was already seen is on the screen at once, while it is read again; what
 * was not leaves the last answer where it is, `behind`, until its own comes. So moving never empties the screen.
 *
 * `read` asks for what `key` names, and is the same from one render to the next while the key is (a useCallback). `down`
 * says why the last reading failed.
 */
export function useKeptAnswers<Answer extends object>(key: string, read: () => Promise<Answer>) {
  const [kept, setKept] = useState<ReadonlyMap<string, Answer>>(() => new Map());
  const [shown, setShown] = useState<string | null>(null);
  const [down, setDown] = useState('');
  const [reads] = useState(latestOnly);
  useResetOn([key], () => setDown(''));
  // what is kept under this key is on the screen from the very render that asks for it
  if (shown !== key && kept.has(key)) setShown(key);

  const load = useCallback(async () => {
    const stillCounts = reads.ask();
    try {
      const came = await read();
      // kept even when the person has moved on: it is still what the server says of its key
      setKept(was => withOneMore(was, key, came));
      if (stillCounts()) setDown('');
    } catch (failure) {
      if (stillCounts()) setDown(getErrorMessage(failure));
    }
  }, [key, read, reads]);
  useEffect(() => { void load(); return reads.forget; }, [load, reads]);

  const own = kept.get(key);
  const last = shown === null ? undefined : kept.get(shown);
  return {
    answer: own ?? last ?? null,
    /** The key of the answer on the screen; null while there is none. */
    answered: own === undefined ? shown : key,
    /** The answer on the screen is of another question: the one asked now is still on its way, or it failed. */
    behind: own === undefined && last !== undefined,
    down, load,
  };
}
