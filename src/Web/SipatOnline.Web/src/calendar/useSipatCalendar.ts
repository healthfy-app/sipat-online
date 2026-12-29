import { useCallback, useEffect, useState } from 'react';
import { getSipatCalendar, type SipatCalendar } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';
import { latestOnly } from '@/lib/latestOnly';

/**
 * The calendar of some months. Other months are another question, and what is on the screen stays there until its answer
 * comes: the months the two have in common are already right, so the page moves on at once and never goes blank. Only the
 * last question counts. A reading that fails keeps what was read before, and `down` says why.
 */
export function useSipatCalendar(month: string | null, span: number) {
  const [calendar, setCalendar] = useState<SipatCalendar | null>(null);
  const [loading, setLoading] = useState(true);
  const [down, setDown] = useState('');
  const [reads] = useState(latestOnly);

  const load = useCallback(async () => {
    const stillCounts = reads.ask();
    setLoading(true);
    try {
      const came = await getSipatCalendar(span, month);
      if (!stillCounts()) return;
      setCalendar(came);
      setDown('');
    } catch (failure) {
      if (stillCounts()) setDown(getErrorMessage(failure));
    } finally {
      if (stillCounts()) setLoading(false);
    }
  }, [month, span, reads]);

  useEffect(() => { void load(); return reads.forget; }, [load, reads]);
  return { calendar, loading, down, load };
}
