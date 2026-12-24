import { useCallback, useRef, type RefObject } from 'react';
import type { LearningLessonProgress, LearningProgress } from '@/api';
import type { SaveReason } from '@sipat/video-player';

/** What happens when the video on stage ends: it goes on once, by the save of its end or by the end itself. */
export function useVideoEnd(selectedLessonRef: RefObject<LearningLessonProgress | null>, goOnAfter: (lessonId: string) => void) {
  const advanceAfterCompletionRef = useRef(false);
  // what the save of the end of the video did: the 'ended' event that follows only advances when neither happened
  const endedSaveRef = useRef<'failed' | 'moved' | null>(null);
  const completedLessonIdsRef = useRef(new Set<string>());

  const forgetEnd = useCallback(() => { endedSaveRef.current = null; }, []);

  const noteProgress = useCallback((progress: LearningProgress) => {
    if (progress.isCompleted) {
      completedLessonIdsRef.current.add(progress.lessonId);
    }
  }, []);

  const saveStarted = useCallback((reason: SaveReason) => {
    if (reason !== 'ended') return;
    advanceAfterCompletionRef.current = true;
    endedSaveRef.current = null;
  }, []);

  const saveWorked = useCallback((progress: LearningProgress, lessonId: string) => {
    if (!progress.isCompleted || !advanceAfterCompletionRef.current) return;
    advanceAfterCompletionRef.current = false;
    endedSaveRef.current = 'moved';
    goOnAfter(lessonId);
  }, [goOnAfter]);

  const saveDidNotWork = useCallback((reason: SaveReason) => {
    if (reason !== 'ended') return;
    advanceAfterCompletionRef.current = false;
    endedSaveRef.current = 'failed';
  }, []);

  /** The player saved the end of the video before this: advance only if that save worked and did not advance already. */
  function videoEnded(endedLessonId: string | undefined) {
    const outcome = endedSaveRef.current;
    endedSaveRef.current = null;
    advanceAfterCompletionRef.current = false;
    if (!endedLessonId || outcome !== null) {
      return;
    }
    if (completedLessonIdsRef.current.has(endedLessonId) ||
      (selectedLessonRef.current?.id === endedLessonId && selectedLessonRef.current.isCompleted)) {
      goOnAfter(endedLessonId);
    }
  }

  return { forgetEnd, noteProgress, saveStarted, saveWorked, saveDidNotWork, videoEnded };
}
