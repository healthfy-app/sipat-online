import { useCallback, useEffect, useRef, useState } from 'react';
import { listCommentMuted, listComments, type CommentDesk, type CommentMuted, type ModeratedComment, type Place } from '@/api';
import { sayError } from '@/lib/errorMessage';
import type { CommentTab } from './commentTab';
import { sampleDesk, sampleMuted } from './sampleComments';

/** What the page of comments reads: the numbers, the list of the tab open, a page at a time, and who is silenced. */
export function useModerationDesk(view: CommentTab, trainingId: string, place: Place, search: string, tasting: boolean) {
  const [desk, setDesk] = useState<CommentDesk | null>(null);
  const [items, setItems] = useState<ModeratedComment[]>([]);
  const [muted, setMuted] = useState<CommentMuted[] | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const asked = useRef(0);
  const ask = useCallback((before?: number) =>
    listComments({ view: view === 'muted' ? 'all' : view, trainingId: trainingId || null, place, q: search, before }), [view, trainingId, place, search]);
  const load = useCallback(() => {
    if (tasting) {
      const sample = sampleDesk(view === 'muted' ? 'all' : view, search);
      setDesk(sample); setItems(sample.items); setMuted(sampleMuted()); setLoading(false);
      return;
    }
    const turn = ++asked.current;
    setLoading(true);
    setError('');
    const list = view === 'muted' ? listCommentMuted().then(setMuted) : Promise.resolve();
    Promise.all([ask(), list]).then(
      ([loaded]) => { if (turn === asked.current) { setDesk(loaded); setItems(loaded.items); setLoading(false); } },
      (failure: unknown) => { if (turn === asked.current) { setError(sayError(failure)); setLoading(false); } });
  }, [ask, view, tasting, search]);
  useEffect(() => { load(); }, [load]);
  // the last one of the page was dealt with, and there are more: they come
  const emptied = !loading && !error && view !== 'muted' && items.length === 0 && (desk?.more ?? false);
  useEffect(() => { if (emptied) load(); }, [emptied, load]);

  const older = async () => {
    const turn = asked.current;
    setLoading(true);
    try {
      const next = await ask(items.at(-1)?.id);
      if (turn !== asked.current) return;
      setItems(current => [...current, ...next.items.filter(item => !current.some(known => known.id === item.id))]);
      setDesk(current => current && { ...current, more: next.more });
    } catch (failure) { setError(sayError(failure)); } finally { if (turn === asked.current) setLoading(false); }
  };

  return { desk, setDesk, items, setItems, muted, setMuted, loading, setLoading, error, setError, ask, load, older };
}
