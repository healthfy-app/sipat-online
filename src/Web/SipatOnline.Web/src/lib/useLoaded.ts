import { useCallback, useEffect, useState } from 'react';
import { getErrorMessage } from './errorMessage';

/**
 * What a screen opens with: read when it opens, and again by `load`. While nothing came, `down` says why. A reading that fails
 * keeps what is already on the screen. `read` and `say` are the same from one render to the next (a function of the api, or a
 * useCallback): another `read` is another question, and is asked at once.
 */
export function useLoaded<Answer>(read: () => Promise<Answer>, say: (failure: unknown) => string = getErrorMessage) {
  const [answer, setAnswer] = useState<Answer | null>(null);
  const [down, setDown] = useState('');
  const load = useCallback(async () => {
    try {
      setAnswer(await read());
      setDown('');
    } catch (failure) {
      setDown(say(failure));
    }
  }, [read, say]);
  useEffect(() => { void load(); }, [load]);
  return { answer, setAnswer, down, load };
}
