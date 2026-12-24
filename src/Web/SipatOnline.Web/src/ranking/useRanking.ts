import { useCallback, useEffect, useRef, useState } from 'react';
import { getRanking, type ParticipantRanking, type RankingBy, type RankingPeriod, type RankingScope } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';

/** How often the ranking is read again while the page is open and on screen. */
const refreshEvery = 60_000;

/** A ranking that comes from nowhere: the one shown to a company whose plan has none. */
export type SampleRanking = (by: RankingBy, scope: RankingScope, period: RankingPeriod) => ParticipantRanking;

export function useRanking(by: RankingBy, scope: RankingScope, period: RankingPeriod, top: number, sample?: SampleRanking, asOperation = false) {
  const [state, setState] = useState<{ data: ParticipantRanking | null; error: string; loading: boolean }>({ data: null, error: '', loading: true });
  const asked = useRef(0);
  const load = useCallback((quiet = false) => {
    if (sample) { setState({ data: sample(by, scope, period), error: '', loading: false }); return; }
    const turn = ++asked.current;
    if (!quiet) setState(current => ({ ...current, error: '', loading: true }));
    getRanking(by, scope, period, top, asOperation).then(
      data => { if (turn === asked.current) setState({ data, error: '', loading: false }); },
      (failure: unknown) => {
        if (turn !== asked.current) return;
        // a quiet refresh that fails leaves what is on screen as it is
        setState(current => quiet && current.data ? { ...current, loading: false }
          : { data: null, error: getErrorMessage(failure, 'Não foi possível carregar o ranking.'), loading: false });
      });
  }, [by, scope, period, top, sample, asOperation]);
  useEffect(() => { load(); }, [load]);
  useEffect(() => {
    const refresh = () => { if (document.visibilityState === 'visible') load(true); };
    const timer = window.setInterval(refresh, refreshEvery);
    document.addEventListener('visibilitychange', refresh);
    return () => { window.clearInterval(timer); document.removeEventListener('visibilitychange', refresh); };
  }, [load]);
  return { ...state, reload: () => load() };
}
