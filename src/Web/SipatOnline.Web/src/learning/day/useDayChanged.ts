import { useCallback, useRef, useState } from 'react';
import { ApiError } from '@/api';

// the video left the day, or the day has another content now: asking the same again can never work
const dayChangedCodes = ['learning.lesson_not_found', 'learning.progress.revision_mismatch'];
// the server's sentence asks for the page to be opened again, which this one has just done by itself
const dayReadAgain = 'Este dia mudou enquanto a página estava aberta. Já está atualizado: é só continuar.';

/**
 * A day that changed under who is on it is read again, and the page says so until a video plays. Once in a row: refused
 * again right after that reading, it is an ordinary error, so the page never loops.
 */
export function useDayChanged(trackId: string | null, readDayAgain: () => void) {
  // both remember their day: the page goes from one day to another without being mounted again
  const [changedDay, setChangedDay] = useState<string | null>(null);
  const readAgain = useRef<string | null>(null);

  // the three stay the same from one render to the next: a video starts again when what starts it changes
  /** Says whether the failure of what was asked of that day was answered by reading it again. */
  const take = useCallback((error: unknown, askedOf: string) => {
    if (!(error instanceof ApiError) || !dayChangedCodes.includes(error.code ?? '')) return false;
    if (readAgain.current === askedOf) { setChangedDay(null); return false; }
    readAgain.current = askedOf;
    setChangedDay(askedOf);
    readDayAgain();
    return true;
  }, [readDayAgain]);
  /** A video could start: the next change of the day is read again too. */
  const started = useCallback(() => { readAgain.current = null; }, []);
  const dismiss = useCallback(() => setChangedDay(null), []);

  return { message: changedDay !== null && changedDay === trackId ? dayReadAgain : '', take, started, dismiss };
}
