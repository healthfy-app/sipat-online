import { useCallback, useRef, useState } from 'react';
import { ApiError } from '@/api';

// the video left the day, or the day has another content now: asking the same again can never work
const dayChangedCodes = ['learning.lesson_not_found', 'learning.progress.revision_mismatch'];

/**
 * A day that changed under who is on it is read again, and the server's sentence stays until a video plays. Once in a
 * row: refused again right after that reading, it is an ordinary error, so the page never loops.
 */
export function useDayChanged(trackId: string | null, readDayAgain: () => void) {
  // both remember their day: the page goes from one day to another without being mounted again
  const [notice, setNotice] = useState<{ trackId: string; message: string } | null>(null);
  const readAgain = useRef<string | null>(null);

  // the three stay the same from one render to the next: a video starts again when what starts it changes
  /** Says whether the failure of what was asked of that day was answered by reading it again. */
  const take = useCallback((error: unknown, askedOf: string) => {
    if (!(error instanceof ApiError) || !dayChangedCodes.includes(error.code ?? '')) return false;
    if (readAgain.current === askedOf) { setNotice(null); return false; }
    readAgain.current = askedOf;
    setNotice({ trackId: askedOf, message: error.message });
    readDayAgain();
    return true;
  }, [readDayAgain]);
  /** A video could start: the next change of the day is read again too. */
  const started = useCallback(() => { readAgain.current = null; }, []);
  const dismiss = useCallback(() => setNotice(null), []);

  return { message: notice?.trackId === trackId ? notice.message : '', take, started, dismiss };
}
