import { useCallback, useEffect, useRef, useState, type Dispatch, type RefObject, type SetStateAction } from 'react';
import {
  recordLearningPlaybackRange,
  saveLearningPosition,
  sendPlaybackQuality,
  startLearningPlayback,
  type LearningExperience,
  type LearningLessonProgress,
  type LearningPlaybackSession,
  type LearningProgress,
} from '@/api';
import type { PlayerQualitySummary, SaveReason, WatchedRange } from '@sipat/video-player';
import { getLearningErrorMessage } from '../learningHelpers';
import { withProgress } from './dayProgress';
import { savedSpan } from './savedSpan';
import { useDayChanged } from './useDayChanged';
import { useVideoEnd } from './useVideoEnd';

/** The playback session of the video on stage and the saves of what is watched in it. */
export function usePlaybackSaves({
  apiTrackId, selectedLessonId, selectedLesson, selectedLessonRef, setExperience, goOnAfter, reload,
}: {
  apiTrackId: string | null;
  selectedLessonId: string | null;
  selectedLesson: LearningLessonProgress | null;
  selectedLessonRef: RefObject<LearningLessonProgress | null>;
  setExperience: Dispatch<SetStateAction<LearningExperience | null>>;
  /** Called once a video counts, by the save of its end or by the end itself. */
  goOnAfter: (lessonId: string) => void;
  /** Reads the day again. */
  reload: () => void;
}) {
  // the session remembers its lesson, so a player never mounts with one lesson's session under another lesson
  const [playbackSession, setPlaybackSession] = useState<(LearningPlaybackSession & { lessonId: string }) | null>(null);
  const [isStartingPlayback, setIsStartingPlayback] = useState(false);
  const [playbackError, setPlaybackError] = useState('');
  const [saveMessage, setSaveMessage] = useState('');
  const [playbackRetry, setPlaybackRetry] = useState(0);
  const [isSaving, setIsSaving] = useState(false);
  const [saveFailed, setSaveFailed] = useState(false);
  const lastSavePositionRef = useRef(0);
  const saveInFlightRef = useRef(false);
  const pendingSaveRef = useRef<Promise<boolean> | null>(null);
  const playbackIdentityRef = useRef('');
  // a session of a video that left the day: what the player still asks to save of it has nowhere to go
  const goneSessionRef = useRef('');
  const { forgetEnd, noteProgress, saveStarted, saveWorked, saveDidNotWork, videoEnded } = useVideoEnd(selectedLessonRef, goOnAfter);
  const { message: dayChangedMessage, take: dayWasRead, started: videoStarted, dismiss: dismissDayChanged } = useDayChanged(apiTrackId, reload);
  const activeSession = playbackSession && playbackSession.lessonId === selectedLesson?.id ? playbackSession : null;
  playbackIdentityRef.current = `${apiTrackId}/${selectedLessonId}/${activeSession?.sessionId}`;

  // the session is of the video, not of its numbers: what a save changes in the lesson does not start another one
  const lessonId = selectedLesson?.id;
  const isExtra = selectedLesson?.isBonus;
  useEffect(() => {
    // an extra plays in the provider's player: no session, no resume, nothing to save
    if (!lessonId || !apiTrackId || isExtra) {
      setPlaybackSession(null);
      setPlaybackError('');
      setIsStartingPlayback(false);
      setSaveMessage('');
      setSaveFailed(false);
      return;
    }

    let active = true;
    setIsStartingPlayback(true);
    setPlaybackSession(null);
    setPlaybackError('');
    setSaveMessage('');
    setSaveFailed(false);
    lastSavePositionRef.current = selectedLessonRef.current?.lastPlaybackPositionMilliseconds ?? 0;
    forgetEnd();

    startLearningPlayback(apiTrackId, lessonId)
      .then((session) => {
        if (active) {
          videoStarted();
          setPlaybackSession({ ...session, lessonId });
        }
      })
      .catch((playbackErrorValue: unknown) => {
        if (active && !dayWasRead(playbackErrorValue, apiTrackId)) {
          setPlaybackError(getLearningErrorMessage(playbackErrorValue));
        }
      })
      .finally(() => {
        if (active) {
          setIsStartingPlayback(false);
        }
      });

    return () => {
      active = false;
    };
  }, [apiTrackId, lessonId, isExtra, playbackRetry, selectedLessonRef, dayWasRead, videoStarted, forgetEnd]);

  const applyProgress = useCallback((progress: LearningProgress) => {
    noteProgress(progress);
    setExperience((current) => current && withProgress(current, progress));
  }, [setExperience, noteProgress]);

  /** Sends one save the player asked for. One at a time; the range is clamped to the lesson's duration. */
  const savePlayback = useCallback(async function save(
    reason: SaveReason, positionMs: number, range: WatchedRange | null,
  ): Promise<boolean> {
    const lesson = selectedLesson;
    const session = activeSession;
    const assignedTrackId = apiTrackId;
    if (!lesson || !session || !assignedTrackId) {
      return true;
    }
    const identity = `${assignedTrackId}/${lesson.id}/${session.sessionId}`;
    // the player saves its last stretch as it goes away, with the page already on another video: it is sent all the same,
    // to the video it is of, and only what the page shows waits for the video to be the one on stage
    const onStage = () => playbackIdentityRef.current === identity;
    while (pendingSaveRef.current) {
      await pendingSaveRef.current;
    }
    if (goneSessionRef.current === session.sessionId) return true;

    const { positionMilliseconds, watched } = savedSpan(lesson, reason, positionMs, range);
    if (!watched && onStage() && Math.abs(positionMilliseconds - lastSavePositionRef.current) < 1) {
      return true;
    }

    saveStarted(reason);
    saveInFlightRef.current = true;
    setIsSaving(true);
    const work = (async () => { try {
      const progress = watched
        ? await recordLearningPlaybackRange(
          assignedTrackId,
          lesson.id,
          { sessionId: session.sessionId, startMilliseconds: watched.start, endMilliseconds: watched.end, positionMilliseconds },
        )
        : await saveLearningPosition(assignedTrackId, lesson.id, positionMilliseconds);
      applyProgress(progress);
      saveWorked(progress, lesson.id);
      // a save that worked says nothing: the bar of the video in the list is what moves
      if (onStage()) {
        lastSavePositionRef.current = positionMilliseconds;
        setSaveMessage('');
        setSaveFailed(false);
      }
      return true;
    } catch (saveError) {
      saveDidNotWork(reason);
      // nobody is on that video any more to try again, and the one on stage has nothing to do with it
      if (!onStage()) return false;
      // nothing left to save: whoever waits for this save to leave the video goes on
      if (dayWasRead(saveError, assignedTrackId)) {
        goneSessionRef.current = session.sessionId;
        setPlaybackSession(null);
        setSaveMessage('');
        setSaveFailed(false);
        return true;
      }
      setSaveMessage(getLearningErrorMessage(saveError));
      setSaveFailed(true);
      return false;
    } })();
    pendingSaveRef.current = work;
    try { return await work; } finally {
      if (pendingSaveRef.current === work) pendingSaveRef.current = null;
      saveInFlightRef.current = false;
      setIsSaving(false);
    }
  }, [activeSession, apiTrackId, applyProgress, dayWasRead, saveDidNotWork, saveStarted, saveWorked, selectedLesson]);

  function sendQuality(summary: PlayerQualitySummary) {
    const lessonId = selectedLesson?.id;
    const sessionId = activeSession?.sessionId;
    if (!apiTrackId || !lessonId || !sessionId) return;
    // the measurement never disturbs the video: a failed report is dropped
    void sendPlaybackQuality(apiTrackId, { ...summary, lessonId, playbackSessionId: sessionId }).catch(() => undefined);
  }

  return {
    activeSession, isStartingPlayback, playbackError, isSaving, saveFailed, saveMessage, saveInFlightRef,
    savePlayback, sendQuality,
    handleVideoEnded: () => videoEnded(selectedLesson?.id),
    /** What the server said when the day changed, until a video plays. */
    dayChangedMessage,
    dismissDayChanged,
    /** The session in use no longer serves: says why, and waits for the person to ask for another. */
    dropSession: (message: string) => { setPlaybackSession(null); setPlaybackError(message); },
    retryPlayback: () => setPlaybackRetry((value) => value + 1),
  };
}
