import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import type { LearningExperience, LearningLessonProgress, LearningProgress } from '@/api';
import { dayNumbers, withProgress } from './dayProgress';

interface Case { name: string; lessons: LearningLessonProgress[]; completedLessonCount: number; progressPercentage: number }
// the same file the server's test reads, so the two counts cannot drift apart
const cases = JSON.parse(readFileSync(resolve(process.cwd(), '../../../tests/shared/day-progress.json'), 'utf8')) as Case[];

describe('dayNumbers', () => {
  it.each(cases)('$name', ({ lessons, completedLessonCount, progressPercentage }) => {
    expect(dayNumbers(lessons)).toEqual({ completedLessonCount, progressPercentage });
  });
});

describe('withProgress', () => {
  // the save answers a whole percentage: the time already known is not rounded down to it
  it('keeps the time watched of the video a save was about', () => {
    const video = (id: string, watchedPercentage: number, watchedMilliseconds: number) =>
      ({ id, durationMilliseconds: 1_000_000, watchedPercentage, watchedMilliseconds, isCompleted: false, isBonus: false });
    const day = { lessons: [video('a', 2, 25_000), video('b', 1, 19_999)], track: {} } as unknown as LearningExperience;
    const saved = { lessonId: 'a', watchedPercentage: 2, isCompleted: false, completedAt: null, lastPlaybackPositionMilliseconds: 25_000 } as LearningProgress;
    expect(withProgress(day, saved).track.progressPercentage).toBe(2);
  });
});
