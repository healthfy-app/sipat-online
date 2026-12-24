import { useEffect, useState } from 'react';
import type { RankingBy, RankingPeriod, RankingScope } from '@/api';

/** What the participant chose to look at in the ranking. */
export function useRankingView() {
  const [by, setBy] = useState<RankingBy>('people');
  const [scope, setScope] = useState<RankingScope>('all');
  const [period, setPeriod] = useState<RankingPeriod>('all');
  // how many of the first ones the list shows: the dots open twenty more each time, and a new view starts again
  const [top, setTop] = useState(10);
  useEffect(() => { setTop(10); }, [by, scope, period]);

  const chooseBy = (next: RankingBy) => {
    setBy(next);
    // a sector is compared inside the company or the unit; the units, inside the company
    if (next === 'unit' || (next === 'sector' && scope === 'sector')) setScope('all');
  };
  const openMore = (after: number) => setTop(current => Math.min(500, Math.max(current, after) + 20));

  return { view: { by, scope, period, top }, chooseBy, setScope, setPeriod, openMore };
}
