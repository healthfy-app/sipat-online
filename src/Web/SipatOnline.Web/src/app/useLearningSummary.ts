import { useCallback, useState } from 'react';
import type { LearningSummary } from '@/learning/LearningPage';

const same = (one: LearningSummary | null, other: LearningSummary | null) => one === other
  || (!!one && !!other && one.percentage === other.percentage && one.completed === other.completed && one.total === other.total && one.word === other.word);

/** The progress the side bar shows: the pages say it often, and only other numbers draw the portal again. */
export function useLearningSummary() {
  const [summary, setSummary] = useState<LearningSummary | null>(null);
  const keep = useCallback((next: LearningSummary | null) => setSummary(current => (same(current, next) ? current : next)), []);
  return [summary, keep] as const;
}
