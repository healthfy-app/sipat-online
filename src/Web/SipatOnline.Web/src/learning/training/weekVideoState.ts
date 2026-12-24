import type { LearningLessonProgress } from '@/api';

export type WeekVideoState = 'done' | 'progress' | 'next' | 'todo';

/** Where the person is in a video of the week; an extra has no progress of its own. */
export function weekVideoState(lesson: LearningLessonProgress, nextId: string | undefined): WeekVideoState {
  if (lesson.isBonus) return 'todo';
  if (lesson.isCompleted) return 'done';
  if (lesson.watchedPercentage > 0) return 'progress';
  return lesson.id === nextId ? 'next' : 'todo';
}
