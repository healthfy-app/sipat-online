import { useCallback, useEffect, useRef, useState, type RefObject } from 'react';
import { useNavigate } from 'react-router-dom';
import type { LearningLessonProgress } from '@/api';
import type { SipatVideoPlayerHandle } from '@sipat/video-player';

/**
 * Nobody leaves a video (another page, another video of the day) before what was watched is saved; when the save fails,
 * the person is warned and decides.
 */
export function useLeaveGuard({
  playerRef, videoRef, saveInFlightRef, saveFailed, selectedLessonId, setSelectedLessonId, setOpenedGames,
}: {
  playerRef: RefObject<SipatVideoPlayerHandle | null>;
  videoRef: RefObject<HTMLVideoElement | null>;
  saveInFlightRef: RefObject<boolean>;
  saveFailed: boolean;
  selectedLessonId: string | null;
  setSelectedLessonId: (lessonId: string) => void;
  setOpenedGames: (opened: readonly string[]) => void;
}) {
  const navigate = useNavigate();
  const switchingLessonRef = useRef(false);
  const [switchingLesson, setSwitchingLesson] = useState(false);
  // a way out (a link, another video) whose save failed: the person is told the part not saved will not count, and decides
  const [unsavedExit, setUnsavedExit] = useState<(() => void) | null>(null);
  // the day "Próximo" is leading to, until it opens there the games placed before the first video
  const startingDay = useRef<string | null>(null);

  /** Leaves the day for another page once what was watched is saved; when it is not, the person is warned and decides. */
  const leaveTo = useCallback((path: string, day: string | null = null) => {
    if (switchingLessonRef.current) return;
    switchingLessonRef.current = true; setSwitchingLesson(true);
    const player = playerRef.current;
    player?.pause();
    const go = () => { startingDay.current = day; navigate(path); };
    // the player sends the quality report first, then the last range
    void (player?.requestSave('leave') ?? Promise.resolve(true)).then(saved => {
      if (saved) go(); else setUnsavedExit(() => go);
    }).finally(() => { switchingLessonRef.current = false; setSwitchingLesson(false); });
  }, [navigate, playerRef]);

  /** The warning's "Tentar de novo": the way out it held is taken once the save works. */
  async function retryUnsavedExit() {
    const go = unsavedExit;
    if (!go) return;
    if (await (playerRef.current?.requestSave('pause') ?? Promise.resolve(true))) { setUnsavedExit(null); go(); }
  }

  async function selectLesson(lesson: LearningLessonProgress) {
    if (switchingLessonRef.current) {
      return;
    }
    if (lesson.id === selectedLessonId) {
      // back at the video on stage, from a game after it
      setOpenedGames([]);
      return;
    }
    switchingLessonRef.current = true; setSwitchingLesson(true);
    const player = playerRef.current;
    player?.pause();
    try {
      if (await (player?.requestSave('pause') ?? Promise.resolve(true))) setSelectedLessonId(lesson.id);
      else setUnsavedExit(() => () => setSelectedLessonId(lesson.id));
    } finally { switchingLessonRef.current = false; setSwitchingLesson(false); }
  }

  useEffect(() => {
    function leave(event: MouseEvent) {
      if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
      const link = event.target instanceof Element ? event.target.closest<HTMLAnchorElement>('a[href]') : null;
      if (!link || link.target || link.hasAttribute('download') || !videoRef.current) return;
      const destination = new URL(link.href, window.location.href);
      if (destination.origin !== window.location.origin || destination.pathname === window.location.pathname) return;
      event.preventDefault();
      leaveTo(`${destination.pathname}${destination.search}${destination.hash}`);
    }
    function beforeUnload(event: BeforeUnloadEvent) {
      if (!videoRef.current || (videoRef.current.paused && !saveInFlightRef.current && !saveFailed)) return;
      event.preventDefault(); event.returnValue = '';
    }
    document.addEventListener('click', leave, true);
    window.addEventListener('beforeunload', beforeUnload);
    return () => {
      document.removeEventListener('click', leave, true);
      window.removeEventListener('beforeunload', beforeUnload);
    };
  }, [leaveTo, saveFailed, saveInFlightRef, videoRef]);

  return {
    switchingLesson, startingDay, leaveTo, selectLesson, unsavedExit, retryUnsavedExit,
    stay: () => setUnsavedExit(null),
    leaveUnsaved: () => { const go = unsavedExit; setUnsavedExit(null); go?.(); },
  };
}
