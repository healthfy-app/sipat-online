import { useCallback, useEffect, useState } from 'react';
import { usePageSize } from '@/components/ui/pagination';
import { latestOnly } from './latestOnly';
import { useResetOn } from './useResetOn';

/**
 * A list the server gives a page at a time. `read` says which list it is: another `read` (another search, another tab)
 * goes back to the first page. An answer that arrives after a newer question was asked no longer counts, and a page that
 * was left with nothing (its last line went away) goes back.
 */
export function useServerPage<Answer extends { items: unknown[]; totalCount: number }>(
  read: (part: { offset: number; limit: number }) => Promise<Answer>,
  explain: (failure: unknown) => string,
) {
  const [size, setSize] = usePageSize();
  const [page, setPage] = useState(0);
  useResetOn([read], () => setPage(0));
  const [shown, setShown] = useState<{ answer: Answer; read: typeof read; page: number; size: number } | null>(null);
  const [down, setDown] = useState('');
  const [busy, setBusy] = useState(true);
  const [lists] = useState(latestOnly);

  /** `quiet` reads again behind what is on the screen, without clearing what went wrong before it answers. */
  const load = useCallback(async (quiet = false) => {
    const stillCounts = lists.ask();
    if (!quiet) { setDown(''); setBusy(true); }
    try {
      const answer = await read({ offset: page * size, limit: size });
      if (!stillCounts()) return;
      if (page > 0 && answer.items.length === 0) { setPage(Math.max(0, Math.min(page, Math.ceil(answer.totalCount / size)) - 1)); return; }
      setShown({ answer, read, page, size });
      setDown('');
      setBusy(false);
    } catch (failure) {
      if (!stillCounts()) return;
      setDown(explain(failure));
      setBusy(false);
    }
  }, [read, page, size, lists, explain]);
  useEffect(() => { void load(); return lists.forget; }, [load, lists]);

  /** Changes what is on the screen by hand; an answer asked for before the change is older than it. */
  const change = useCallback((next: (answer: Answer) => Answer) => {
    lists.forget();
    setShown(now => now && { ...now, answer: next(now.answer) });
  }, [lists]);

  return {
    answer: shown?.answer ?? null,
    /** The answer on the screen is not the one of what is asked now: it is still on its way, or it failed. */
    behind: shown !== null && (shown.read !== read || shown.page !== page || shown.size !== size),
    down, busy, page, setPage, size, setSize, load, change,
  };
}
