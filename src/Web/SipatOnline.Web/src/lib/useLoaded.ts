import { useCallback, useEffect, useState } from 'react';
import { getErrorMessage } from './errorMessage';
import { latestOnly } from './latestOnly';
import { useResetOn } from './useResetOn';

/**
 * What a screen opens with: read when it opens, and again by `load`. While nothing came, `down` says why. A reading that fails
 * keeps what is already on the screen, and an answer that arrives after a newer one was asked no longer counts. `read` and
 * `say` are the same from one render to the next (a function of the api, or a useCallback): another `read` is another
 * question, asked at once, with the screen back to having nothing.
 */
export function useLoaded<Answer>(read: () => Promise<Answer>, say: (failure: unknown) => string = getErrorMessage) {
  const [answer, setAnswer] = useState<Answer | null>(null);
  const [down, setDown] = useState('');
  const [reads] = useState(latestOnly);
  useResetOn([read], () => { setAnswer(null); setDown(''); });
  const load = useCallback(async () => {
    const stillCounts = reads.ask();
    try {
      const came = await read();
      if (!stillCounts()) return;
      setAnswer(came);
      setDown('');
    } catch (failure) {
      if (stillCounts()) setDown(say(failure));
    }
  }, [read, say, reads]);
  useEffect(() => { void load(); return reads.forget; }, [load, reads]);
  return { answer, setAnswer, down, load };
}
