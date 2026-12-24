import { useEffect, useRef, type RefObject } from 'react';
import { useLocation } from 'react-router-dom';
import type { LearningActivity, LearningExperience, LearningLessonProgress } from '@/api';
import type { SipatVideoPlayerHandle } from '@sipat/video-player';
import { dayPlace, type DayStep } from './dayLessons';

/** What takes the day forward by itself: "Próximo", the video that starts alone and the games before the first one. */
export function useDayAdvance({
  experience, selectedLesson, activities, sessionId, startingDay, playerRef, videoRef, setGoingOn, dayChanged,
}: {
  experience: LearningExperience | null;
  selectedLesson: LearningLessonProgress | null;
  activities: LearningActivity[];
  sessionId: string | undefined;
  startingDay: RefObject<string | null>;
  playerRef: RefObject<SipatVideoPlayerHandle | null>;
  videoRef: RefObject<HTMLVideoElement | null>;
  setGoingOn: (goingOn: boolean) => void;
  dayChanged: string;
}) {
  // arrived by a button that plays, or the day went on by itself: the video that comes to the stage starts, once
  const { state: arrival } = useLocation();
  const playAsked = useRef(!!(arrival as { play?: boolean } | null)?.play);
  const startActivity = useRef<((activityId: string, goOn?: () => void) => void) | null>(null);

  // after the day changed, the video that comes waits for a tap, with what happened still in sight
  useEffect(() => { if (dayChanged) playAsked.current = false; }, [dayChanged]);

  useEffect(() => {
    const video = videoRef.current;
    if (!sessionId || !video || !playAsked.current) return;
    // after the player put the video where the person stopped; a browser that refuses leaves it ready to be played
    const start = () => { playAsked.current = false; playerRef.current?.play().catch(() => undefined); };
    if (video.readyState >= 1) { start(); return; }
    video.addEventListener('loadedmetadata', start, { once: true });
    return () => video.removeEventListener('loadedmetadata', start);
  }, [sessionId, playerRef, videoRef]);

  useEffect(() => {
    if (!experience || !selectedLesson || !activities.length || startingDay.current !== experience.track.id) return;
    startingDay.current = null;
    // who is already past the first video has those games behind
    if (experience.lessons.some(lesson => !lesson.isBonus && lesson.position < selectedLesson.position)) return;
    const open = ([first, ...rest]: LearningActivity[]) => { if (first) startActivity.current?.(first.id, () => open(rest)); };
    open(activities.filter(item => item.timeMilliseconds === null && item.afterVideoCount === 0));
  }, [activities, experience, selectedLesson, startingDay]);

  /**
   * "Próximo": a video comes to the stage; a game opens over it and, once played or skipped, leads to what comes after.
   * `play`: the day is going on by itself (the countdown closed), so the video that comes to the stage starts too.
   */
  function goForward(
    steps: DayStep[], selectLesson: (lesson: LearningLessonProgress) => Promise<void>, opened: readonly string[], play = false,
  ) {
    const { next } = dayPlace(steps, selectedLesson?.id, opened);
    if (next?.kind === 'video') {
      if (play) playAsked.current = true;
      void selectLesson(next.lesson);
    } else if (next) {
      // the countdown does not come back when the game closes
      setGoingOn(false);
      playerRef.current?.pause();
      startActivity.current?.(next.id, () => goForward(steps, selectLesson, [...opened, next.id], play));
    }
  }

  return { startActivity, goForward };
}
