import type { LearningExperience, LearningProgress } from '@/api';
import { houseLessons } from '../learningHelpers';

/** The day with what a save answered: the video it was about and the numbers of the day. */
export function withProgress(day: LearningExperience, progress: LearningProgress): LearningExperience {
  const lessons = day.lessons.map((lesson) =>
    lesson.id === progress.lessonId
      ? {
          ...lesson,
          lastPlaybackPositionMilliseconds: progress.lastPlaybackPositionMilliseconds,
          watchedPercentage: progress.watchedPercentage,
          isCompleted: progress.isCompleted,
          completedAt: progress.completedAt,
        }
      : lesson,
  );
  // an extra never counts: only the house videos make the numbers of the day
  const counted = houseLessons(lessons);
  const completedLessonCount = counted.filter((lesson) => lesson.isCompleted).length;
  const totalDuration = counted.reduce((total, lesson) => total + lesson.durationMilliseconds, 0);
  const watchedDuration = counted.reduce(
    (total, lesson) => total + lesson.durationMilliseconds * lesson.watchedPercentage / 100,
    0,
  );

  return {
    ...day,
    lessons,
    track: {
      ...day.track,
      completedLessonCount,
      progressPercentage: counted.length > 0 && completedLessonCount === counted.length
        ? 100
        : totalDuration === 0 ? 0 : Math.min(99, Math.floor(watchedDuration * 100 / totalDuration)),
    },
  };
}
