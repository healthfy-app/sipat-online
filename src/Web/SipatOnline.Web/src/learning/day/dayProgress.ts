import type { LearningExperience, LearningLessonProgress, LearningProgress } from '@/api';
import { houseLessons } from '../learningHelpers';

/** The day with what a save answered: the video it was about and the numbers of the day. */
export function withProgress(day: LearningExperience, progress: LearningProgress): LearningExperience {
  // the last save of a video can answer with another day on screen
  if (!day.lessons.some((lesson) => lesson.id === progress.lessonId)) return day;
  const lessons = day.lessons.map((lesson) =>
    lesson.id === progress.lessonId
      ? {
          ...lesson,
          lastPlaybackPositionMilliseconds: progress.lastPlaybackPositionMilliseconds,
          watchedPercentage: progress.watchedPercentage,
          isCompleted: progress.isCompleted,
          completedAt: progress.completedAt,
          // the save answers no time watched: what was known, or what its percentage says if that is more
          watchedMilliseconds: Math.max(lesson.watchedMilliseconds ?? 0, Math.floor(lesson.durationMilliseconds * progress.watchedPercentage / 100)),
        }
      : lesson,
  );
  return { ...day, lessons, track: { ...day.track, ...dayNumbers(lessons) } };
}

/**
 * The videos finished and the percentage of a day, as the server counts them (DayProgress): the time watched over the
 * length of the day, rounded down, and a hundred only once every video is finished. tests/shared/day-progress.json
 * holds the cases both sides are tested with.
 */
export function dayNumbers(lessons: LearningLessonProgress[]) {
  // an extra never counts: only the house videos make the numbers of the day
  const counted = houseLessons(lessons);
  const completedLessonCount = counted.filter((lesson) => lesson.isCompleted).length;
  const totalDuration = counted.reduce((total, lesson) => total + lesson.durationMilliseconds, 0);
  const watchedDuration = counted.reduce((total, lesson) => total
    + (lesson.watchedMilliseconds ?? Math.floor(lesson.durationMilliseconds * lesson.watchedPercentage / 100)), 0);
  return {
    completedLessonCount,
    progressPercentage: counted.length > 0 && completedLessonCount === counted.length
      ? 100
      : totalDuration === 0 ? 0 : Math.min(99, Math.floor(watchedDuration * 100 / totalDuration)),
  };
}
