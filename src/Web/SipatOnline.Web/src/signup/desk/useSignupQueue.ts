import { useCallback, useEffect, useState } from 'react';
import { listSignupRequests, type SignupQueue } from '@/api';
import { latestOnly } from '@/lib/latestOnly';
import { usePlaceReset } from '@/trainings/audience/unitScope';
import { say, signupChanged } from '@/signup/signupText';
import { useRetryLater } from '@/signup/useRetryLater';
import { SAFETY_NET } from './useSignupPulse';
import { useDebounced } from '@/lib/useDebounced';
import { useResetOn } from '@/lib/useResetOn';

/**
 * A page of who is waiting, by one link or by any and as searched, with who of it is selected. It reads again by itself,
 * quietly, except while something is being decided (`working`).
 */
export function useSignupQueue({ place, working, linkId }: { place: string | null; working: string; linkId?: string }) {
  const [query, setQuery] = useState('');
  const search = useDebounced(query.trim(), 300);
  const [queue, setQueue] = useState<SignupQueue | null>(null);
  const [offset, setOffset] = useState(0);
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [error, setError] = useState('');

  useResetOn([search, linkId], () => setOffset(0));
  usePlaceReset(() => { setOffset(0); setSelected(new Set()); });

  const [reads] = useState(latestOnly);
  const retry = useRetryLater();
  const load = useCallback(async function read(quiet = false): Promise<void> {
    const isLatest = reads.ask();
    retry.cancel();
    try {
      const found = await listSignupRequests({ place, linkId, q: search, offset });
      if (!isLatest()) return;
      setQueue(found);
      if (!quiet) setError('');
      // who was decided elsewhere is not selected any more
      setSelected(current => new Set([...current].filter(id => found.items.some(item => item.id === id))));
    } catch (failed) {
      if (!isLatest()) return;
      if (!quiet) setError(say(failed));
      // the pulse does not tell twice about the same change
      retry.again(() => void read(quiet), failed);
    }
  }, [place, linkId, search, offset, retry, reads]);
  useEffect(() => { void load(); }, [load]);
  // who signs up appears at once (see useSignupPulse); the slow round is for what changes without anyone arriving
  useEffect(() => {
    const refresh = () => { if (!document.hidden && !working) void load(true); };
    const timer = window.setInterval(refresh, SAFETY_NET);
    window.addEventListener(signupChanged, refresh);
    return () => { window.clearInterval(timer); window.removeEventListener(signupChanged, refresh); };
  }, [load, working]);
  // the last of a page was decided: the page before it
  useEffect(() => { if (queue && queue.items.length === 0 && offset > 0) setOffset(0); }, [queue, offset]);

  return { query, setQuery, search, queue, offset, setOffset, selected, setSelected, error, setError, load };
}
