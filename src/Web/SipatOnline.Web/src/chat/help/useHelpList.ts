import { useCallback, useEffect, useRef, useState } from 'react';
import type { HelpRow } from '@/api';
import { sayError } from '@/lib/errorMessage';
import { followed, refreshed } from './helpText';

/**
 * A list of requests for help, a page at a time. `ask` is what the screen asks for (its view, its search): another one starts
 * the list again. Read again quietly, it follows what changed without losing the pages already brought. The answer to what was
 * asked last is the one that shows.
 */
export function useHelpList<Desk extends { items: HelpRow[]; more: boolean }>(ask: (offset: number) => Promise<Desk>) {
  const [desk, setDesk] = useState<Desk | null>(null);
  const [items, setItems] = useState<HelpRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const asked = useRef(0);

  const load = useCallback((offset = 0, quiet = false) => {
    const turn = ++asked.current;
    if (!quiet) setLoading(true);
    ask(offset).then(loaded => {
      if (turn !== asked.current) return;
      setDesk(loaded);
      setItems(current => (offset > 0 ? followed(current, loaded.items) : quiet ? refreshed(current, loaded.items) : loaded.items));
      setError('');
      setLoading(false);
    }, (failure: unknown) => { if (turn === asked.current) { setError(sayError(failure)); setLoading(false); } });
  }, [ask]);
  useEffect(() => { load(); }, [load]);

  return { desk, items, loading, error, load, clear: () => setItems([]) };
}
