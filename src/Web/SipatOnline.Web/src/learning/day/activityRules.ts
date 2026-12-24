import type { LearningActivity } from '@/api';
import type { Checkpoint } from '@sipat/video-player';

/** The game placed after that many videos of the day that was neither played nor opened in this sitting. */
export function dueAtBoundary(activities: readonly LearningActivity[], opened: ReadonlySet<string>, count: number) {
  return activities.find(item => !item.outcome && !opened.has(item.id) &&
    item.timeMilliseconds === null && item.afterVideoCount === count);
}

/** The activities at a moment of this video. */
export function checkpointsOf(activities: readonly LearningActivity[], lessonId: string | null, opened: ReadonlySet<string>): Checkpoint[] {
  return activities
    .filter(item => item.lessonId === lessonId && item.timeMilliseconds !== null)
    .map(item => ({ id: item.id, seconds: item.timeMilliseconds! / 1000, title: item.module.title,
      done: !!item.outcome || opened.has(item.id) }));
}
