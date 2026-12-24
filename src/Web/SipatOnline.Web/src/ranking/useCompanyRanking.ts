import { useCallback, useEffect, useState } from 'react';
import { getCompanyRanking, type CompanyRanking, type Place, type RankingPeriod } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';
import { latestOnly } from '@/lib/latestOnly';

/** The company's ranking for what was chosen on the page, read again whenever that changes. */
export function useCompanyRanking({ place, sectorId, period, q, skip, take }: {
  place: Place; sectorId: string | null; period: RankingPeriod; q: string; skip: number; take: number;
}) {
  const [data, setData] = useState<CompanyRanking | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [asked] = useState(latestOnly);

  const load = useCallback(() => {
    const counts = asked.ask();
    setLoading(true); setError('');
    getCompanyRanking({ place, sectorId, period, q, skip, take }).then(
      loaded => { if (counts()) { setData(loaded); setLoading(false); } },
      (failure: unknown) => { if (counts()) { setError(getErrorMessage(failure, 'Não foi possível carregar o ranking.')); setLoading(false); } });
  }, [place, sectorId, period, q, skip, take, asked]);
  useEffect(() => { load(); }, [load]);

  return { data, loading, error, load };
}
