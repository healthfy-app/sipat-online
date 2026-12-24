import { useEffect, useEffectEvent, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { listReadyTrainings, type ReadyTraining } from '@/api';
import { addDays, newDay } from './model';
import { daysOf, nextMonday } from './tray/readyModel';
import type { BuilderState } from './useBuilderState';

/**
 * On a plan that does not build: the ready training open to be seen before the company uses it, and the demonstration,
 * where the whole board moves and nothing of it is kept.
 */
export function useTaste(state: BuilderState, { readyId, isNew, fixed, tasting, basePath, taste, load }: {
  readyId: string | null; isNew: boolean; fixed: boolean; tasting: boolean; basePath: string;
  /** Turns the demonstration on and off, in the address. */
  taste: (on: boolean) => void;
  load: () => Promise<void>;
}) {
  const navigate = useNavigate();
  const { loading, days, setName, setDays, setOpensByDay, setStage, setRemoved, setNotice, setShowIssues } = state;
  const [ready, setReady] = useState<ReadyTraining | null>(null);
  const [lookedFor, setLookedFor] = useState<string | null>(null);
  const showReady = (shown: ReadyTraining) => { setName(shown.title); setDays(daysOf(shown)); setOpensByDay(shown.opensByDay === true); setStage('grid'); };
  const showFound = useEffectEvent(showReady);
  useEffect(() => {
    if (!readyId) { setReady(null); setLookedFor(null); return; }
    let current = true;
    listReadyTrainings().catch(() => []).then(list => {
      if (!current) return;
      const found = list.find(item => item.courseId === readyId) ?? null;
      setReady(found); setLookedFor(readyId);
      if (found) showFound(found);
    });
    return () => { current = false; };
  }, [readyId]);
  // a new one, on a plan that does not build: the board opens to be tried
  const adrift = fixed && isNew && !readyId && !loading;
  const tryIt = useEffectEvent(() => taste(true));
  useEffect(() => { if (adrift) tryIt(); }, [adrift]);

  // a demonstration starts on the board, with the days of a week (a ready training: its own days, dated)
  const startTaste = tasting && isNew && !loading && (readyId ? ready !== null : days.length === 0);
  useEffect(() => {
    if (!startTaste) return;
    const monday = nextMonday();
    setDays(current => (current.length > 0 ? current.map((day, index) => ({ ...day, date: addDays(monday, index) })) : Array.from({ length: 5 }, (_, index) => newDay(index, addDays(monday, index)))));
    setStage('grid');
  }, [startTaste, setDays, setStage]);

  /** Out of the demonstration: the training as it is, with nothing of what was tried; a new one goes back to the list. */
  function leaveTaste() {
    setRemoved(null); setNotice(''); setShowIssues(false);
    if (isNew && !ready) { navigate(basePath); return; }
    taste(false);
    if (ready) showReady(ready); else void load();
  }

  return { ready, adrift, looking: readyId !== lookedFor, leaveTaste };
}
