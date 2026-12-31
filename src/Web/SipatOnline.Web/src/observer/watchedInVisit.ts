import type { LearningExperience, LearningLessonProgress, LearningProgress } from '@/api';
import { withProgress } from '@/learning/day/dayProgress';
import { limits } from '@/lib/limits';

/**
 * How far the observer went in each video, kept for the visit only. For who takes the training, what counts is what was
 * watched; the observer goes wherever they want in a video, so it is the farthest point they reached. At the end it is
 * finished, and they see what comes after a finished video without having to watch all of it.
 */
export function watchedInVisit() {
  const videos = new Map<string, LearningProgress>();
  return {
    /** The day with what was watched of it in this visit. */
    over: (day: LearningExperience): LearningExperience => [...videos.values()].reduce(withProgress, day),

    /** The player is at a point of the video, having been at another farther on; answers what the server answers to a save. */
    reach(lesson: LearningLessonProgress, positionMilliseconds: number, farthestMilliseconds = positionMilliseconds): LearningProgress {
      const before = videos.get(lesson.id);
      const now = new Date().toISOString();
      const reached = Math.min(100, Math.floor(farthestMilliseconds * 100 / lesson.durationMilliseconds));
      const watchedPercentage = Math.max(before?.watchedPercentage ?? 0, reached);
      const isCompleted = watchedPercentage >= limits.completionPercent;
      const progress: LearningProgress = {
        lessonId: lesson.id,
        durationMilliseconds: lesson.durationMilliseconds,
        lastPlaybackPositionMilliseconds: positionMilliseconds,
        watchedPercentage,
        isCompleted,
        firstStartedAt: before?.firstStartedAt ?? now,
        lastAccessedAt: now,
        completedAt: before?.completedAt ?? (isCompleted ? now : null),
      };
      videos.set(lesson.id, progress);
      return progress;
    },
  };
}

export type WatchedInVisit = ReturnType<typeof watchedInVisit>;
