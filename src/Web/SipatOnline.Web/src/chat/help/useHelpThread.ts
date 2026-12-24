import { useCallback, useEffect, useRef, useState } from 'react';
import type { HelpThread } from '@/api';
import { sayError } from '@/lib/errorMessage';
import { useWhileSeen } from '@/lib/useWhileSeen';
import { lastOf } from './helpText';
import type { HelpTalk } from './kinds';

const EVERY = 5_000;

/** What a screen does with the request it is showing: run something on it that gives it back changed. */
export type HelpAct = (work: (id: number) => Promise<HelpThread>) => Promise<void>;

/** The request as the server has it, asked again every few seconds; what is done to it and what of it was read. */
export function useHelpThread(id: number, talk: HelpTalk, onThread?: (thread: HelpThread) => void, onChanged?: () => void) {
  const [thread, setThread] = useState<HelpThread | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  // an answer that left the server before something was sent here does not put the old conversation back
  const turn = useRef(0);
  const read = useRef(0);
  const tell = useRef({ onThread, onChanged });
  tell.current = { onThread, onChanged };

  const take = useCallback((next: HelpThread) => { setThread(next); tell.current.onThread?.(next); }, []);
  const load = useCallback(async (quiet: boolean) => {
    const mine = turn.current;
    try {
      const next = await talk.get(id);
      if (mine === turn.current) { take(next); if (!quiet) setError(''); }
    } catch (failure) { if (!quiet && mine === turn.current) setError(sayError(failure)); }
  }, [id, talk, take]);
  useEffect(() => { void load(false); return () => { turn.current += 1; }; }, [load]);
  // what is being sent now comes back with the conversation: an older one read meanwhile would take it off the screen
  useWhileSeen(() => load(true), busy ? null : EVERY);

  const act: HelpAct = async work => {
    if (busy) return;
    turn.current += 1;
    setBusy(true);
    setError('');
    try { take(await work(id)); tell.current.onChanged?.(); } catch (failure) { setError(sayError(failure)); } finally { setBusy(false); }
  };

  const answer = thread?.asking ? lastOf(thread.messages, item => item.side !== 'requester')?.id ?? 0 : 0;
  useEffect(() => {
    if (!talk.read || answer <= read.current) return;
    read.current = answer;
    talk.read(id, answer).then(() => tell.current.onChanged?.(), () => { read.current = 0; });
  }, [talk, id, answer]);

  return { thread, busy, error, act, answer };
}
