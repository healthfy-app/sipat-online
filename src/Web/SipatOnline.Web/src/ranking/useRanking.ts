import { useCallback, useEffect, useState } from 'react';
import { getRanking, type ParticipantRanking, type RankingBy, type RankingPeriod, type RankingScope } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';
import { latestOnly } from '@/lib/latestOnly';
import { useWhileSeen } from '@/lib/useWhileSeen';

/** How often the ranking is read again while the page is open and on screen. */
const refreshEvery = 60_000;

/** A ranking that comes from nowhere: the one shown to a company whose plan has none. */
export type SampleRanking = (by: RankingBy, scope: RankingScope, period: RankingPeriod) => ParticipantRanking;

/** What is being looked at: who is compared, where, over which days, and how many of the first ones. */
type RankingView = { by: RankingBy; scope: RankingScope; period: RankingPeriod; top: number };

export function useRanking({ by, scope, period, top }: RankingView, sample?: SampleRanking, asOperation = false) {
  const [state, setState] = useState<{ data: ParticipantRanking | null; error: string; loading: boolean }>({ data: null, error: '', loading: true });
  const [asked] = useState(latestOnly);
  const load = useCallback((quiet = false) => {
    if (sample) { setState({ data: sample(by, scope, period), error: '', loading: false }); return; }
    const counts = asked.ask();
    if (!quiet) setState(current => ({ ...current, error: '', loading: true }));
    getRanking(by, scope, period, top, asOperation).then(
      data => { if (counts()) setState({ data, error: '', loading: false }); },
      (failure: unknown) => {
        if (!counts()) return;
        // a quiet refresh that fails leaves what is on screen as it is
        setState(current => quiet && current.data ? { ...current, loading: false }
          : { data: null, error: getErrorMessage(failure, 'Não foi possível carregar o ranking.'), loading: false });
      });
  }, [by, scope, period, top, sample, asOperation, asked]);
  useEffect(() => { load(); }, [load]);
  useWhileSeen(() => load(true), refreshEvery);
  return { ...state, reload: () => load() };
}
