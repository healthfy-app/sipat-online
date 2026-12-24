import { useEffect, useEffectEvent, useRef } from 'react';
import { useSearchParams } from 'react-router-dom';
import type { SipatVideoPlayerHandle } from '@sipat/video-player';
import type { LearningSummary } from '../learningHelpers';
import { askedLesson } from './loadDay';
import { useCountdown } from './useCountdown';
import { useDayAdvance } from './useDayAdvance';
import { useDayLoad } from './useDayLoad';
import { useDayTraining } from './useDayTraining';
import { useLeaveGuard } from './useLeaveGuard';
import { usePlaybackSaves } from './usePlaybackSaves';

/** Everything that moves while a day is watched: what was read, the video on stage, its saves and where it goes next. */
export function useLearnerDay({ participantId, resumeLessonId, setSummary, trackId }: {
  /** Who is signed in: the list of days the trainings' pages read a moment ago is theirs. */
  participantId?: string;
  resumeLessonId: string | null;
  setSummary?: (summary: LearningSummary | null) => void;
  trackId: string;
}) {
  const [query] = useSearchParams();
  const askedVideoId = query.get('video');
  // what the address asks for (?video=, or ?lesson= to resume): read when the day arrives, and followed while on it
  const asked = useRef({ video: askedVideoId, lesson: resumeLessonId });
  asked.current = { video: askedVideoId, lesson: resumeLessonId };
  const videoRef = useRef<HTMLVideoElement>(null);
  const playerRef = useRef<SipatVideoPlayerHandle>(null);

  const load = useDayLoad(trackId, participantId, asked);
  const { selectedLessonId, setSelectedLessonId, selectedLesson, selectedLessonRef, experienceRef } = load;
  const countdown = useCountdown(selectedLessonId, selectedLessonRef);
  const { setOpenedGames, setGoingOn, goOnAfter } = countdown;
  const saves = usePlaybackSaves({
    apiTrackId: load.apiTrackId, selectedLessonId, selectedLesson, selectedLessonRef, setExperience: load.setExperience, goOnAfter, reload: load.readAgain,
  });
  const guard = useLeaveGuard({
    playerRef, videoRef, saveInFlightRef: saves.saveInFlightRef, saveFailed: saves.saveFailed, selectedLessonId, setSelectedLessonId, setOpenedGames,
  });
  const { startActivity, goForward } = useDayAdvance({
    experience: load.experience, selectedLesson, activities: load.activities, sessionId: saves.activeSession?.sessionId,
    startingDay: guard.startingDay, playerRef, videoRef, setGoingOn, dayChanged: saves.dayChangedMessage,
  });
  const trainingPath = useDayTraining(load.assignedTracks, load.experience, setSummary);

  // another video of the same day asked by the address: it comes to the stage as a tap on the list brings it (what was
  // watched is saved first), and the day is not loaded again
  const followAddress = useEffectEvent(() => {
    const lesson = experienceRef.current && askedLesson(experienceRef.current.lessons, asked.current);
    if (lesson) void guard.selectLesson(lesson);
  });
  useEffect(() => { followAddress(); }, [askedVideoId, resumeLessonId]);

  return { load, countdown, saves, guard, startActivity, goForward, playerRef, videoRef, trainingPath };
}

export type LearnerDay = ReturnType<typeof useLearnerDay>;
