import { useRef, useState } from 'react';
import { ApiError } from '@/api';

// the video left the day, or the day has another content now: asking the same again can never work
const dayChangedCodes = ['learning.lesson_not_found', 'learning.progress.revision_mismatch'];

/**
 * A day that changed under who is on it is read again, and the server's sentence stays until a video plays. Once in a
 * row: refused again right after that reading, it is an ordinary error, so the page never loops.
 */
export function useDayChanged(trackId: string, readDayAgain: () => void) {
  // both remember their day: the page goes from one day to another without being mounted again
  const [notice, setNotice] = useState<{ trackId: string; message: string } | null>(null);
  const readAgain = useRef<string | null>(null);

  return {
    message: notice?.trackId === trackId ? notice.message : '',
    /** Says whether the failure was answered by reading the day again. */
    take(error: unknown) {
      if (!(error instanceof ApiError) || !dayChangedCodes.includes(error.code ?? '')) return false;
      if (readAgain.current === trackId) { setNotice(null); return false; }
      readAgain.current = trackId;
      setNotice({ trackId, message: error.message });
      readDayAgain();
      return true;
    },
    /** A video could start: the next change of the day is read again too. */
    started: () => { readAgain.current = null; },
    dismiss: () => setNotice(null),
  };
}
