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
import { isExternalLesson } from './dayLessons';
import { withProgress } from './dayProgress';
import { useDayChanged } from './useDayChanged';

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
  const advanceAfterCompletionRef = useRef(false);
  // what the save of the end of the video did: the 'ended' event that follows only advances when neither happened
  const endedSaveRef = useRef<'failed' | 'moved' | null>(null);
  const completedLessonIdsRef = useRef(new Set<string>());
  // a session of a video that left the day: what the player still asks to save of it has nowhere to go
  const goneSessionRef = useRef('');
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
      return;
    }

    let active = true;
    setIsStartingPlayback(true);
    setPlaybackSession(null);
    setPlaybackError('');
    setSaveMessage('');
    lastSavePositionRef.current = selectedLessonRef.current?.lastPlaybackPositionMilliseconds ?? 0;
    endedSaveRef.current = null;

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
  }, [apiTrackId, lessonId, isExtra, playbackRetry, selectedLessonRef, dayWasRead, videoStarted]);

  const applyProgress = useCallback((progress: LearningProgress) => {
    if (progress.isCompleted) {
      completedLessonIdsRef.current.add(progress.lessonId);
    }
    setExperience((current) => current && withProgress(current, progress));
  }, [setExperience]);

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
    while (pendingSaveRef.current) {
      await pendingSaveRef.current;
    }
    if (playbackIdentityRef.current !== identity || goneSessionRef.current === session.sessionId) return true;

    const clamp = (value: number) => Math.min(lesson.durationMilliseconds, Math.max(0, value));
    const positionMilliseconds = clamp(positionMs);
    const rangeStart = range === null ? null : clamp(range.startMs);
    // a provider video that ended was watched to its end, even when the length typed in the editor was a bit longer
    const rangeEnd = range === null ? null
      : reason === 'ended' && isExternalLesson(lesson) ? lesson.durationMilliseconds : clamp(range.endMs);
    // a range that clamping leaves under 1 ms is saved as a position only
    const hasRange = rangeStart !== null && rangeEnd !== null && rangeEnd - rangeStart >= 1;
    if (!hasRange && Math.abs(positionMilliseconds - lastSavePositionRef.current) < 1) {
      return true;
    }

    if (reason === 'ended') {
      advanceAfterCompletionRef.current = true;
      endedSaveRef.current = null;
    }
    const advanceToNextLessonIfCompleted = (progress: LearningProgress) => {
      if (!progress.isCompleted || !advanceAfterCompletionRef.current) return;
      advanceAfterCompletionRef.current = false;
      endedSaveRef.current = 'moved';
      goOnAfter(lesson.id);
    };
    saveInFlightRef.current = true;
    setIsSaving(true);
    const work = (async () => { try {
      const progress = hasRange
        ? await recordLearningPlaybackRange(
          assignedTrackId,
          lesson.id,
          { sessionId: session.sessionId, startMilliseconds: rangeStart, endMilliseconds: rangeEnd, positionMilliseconds },
        )
        : await saveLearningPosition(assignedTrackId, lesson.id, positionMilliseconds);
      applyProgress(progress);
      advanceToNextLessonIfCompleted(progress);
      // a save that worked says nothing: the bar of the video in the list is what moves
      if (playbackIdentityRef.current === identity) {
        lastSavePositionRef.current = positionMilliseconds;
        setSaveMessage('');
        setSaveFailed(false);
      }
      return true;
    } catch (saveError) {
      if (reason === 'ended') {
        advanceAfterCompletionRef.current = false;
        endedSaveRef.current = 'failed';
      }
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
  }, [activeSession, apiTrackId, applyProgress, dayWasRead, goOnAfter, selectedLesson]);

  /** The player saved the end of the video before this: advance only if that save worked and did not advance already. */
  function handleVideoEnded() {
    const endedLessonId = selectedLesson?.id;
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

  function sendQuality(summary: PlayerQualitySummary) {
    const lessonId = selectedLesson?.id;
    const sessionId = activeSession?.sessionId;
    if (!apiTrackId || !lessonId || !sessionId) return;
    // the measurement never disturbs the video: a failed report is dropped
    void sendPlaybackQuality(apiTrackId, { ...summary, lessonId, playbackSessionId: sessionId }).catch(() => undefined);
  }

  return {
    activeSession, isStartingPlayback, playbackError, isSaving, saveFailed, saveMessage, saveInFlightRef,
    savePlayback, handleVideoEnded, sendQuality,
    /** What the server said when the day changed, until a video plays. */
    dayChangedMessage,
    dismissDayChanged,
    /** The session in use no longer serves: says why, and waits for the person to ask for another. */
    dropSession: (message: string) => { setPlaybackSession(null); setPlaybackError(message); },
    retryPlayback: () => setPlaybackRetry((value) => value + 1),
  };
}
