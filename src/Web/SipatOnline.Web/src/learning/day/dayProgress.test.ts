import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import type { LearningLessonProgress } from '@/api';
import { dayNumbers } from './dayProgress';

interface Case { name: string; lessons: LearningLessonProgress[]; completedLessonCount: number; progressPercentage: number }
// the same file the server's test reads, so the two counts cannot drift apart
const cases = JSON.parse(readFileSync(resolve(process.cwd(), '../../../tests/shared/day-progress.json'), 'utf8')) as Case[];

describe('dayNumbers', () => {
  it.each(cases)('$name', ({ lessons, completedLessonCount, progressPercentage }) => {
    expect(dayNumbers(lessons)).toEqual({ completedLessonCount, progressPercentage });
  });
});
