import { useEffect, useEffectEvent } from 'react';
import { saveSipatPlan, updateSipatEvent, type createSipatEvent } from '@/api';
import { partWord } from '@/trainings/partWord';
import { endsOnOf, withPeriod } from './builderDays';
import { addDays, isValidDate, toProgramDay, withDayWord } from './model';
import type { BuilderState } from './useBuilderState';

/** A draft saving itself; returns whether this training does. */
export function useAutoSave(state: BuilderState, { isNew, template, held, basePath, firstDate, lastDate, createTraining }: {
  isNew: boolean; template: boolean; held: boolean; basePath: string; firstDate: string; lastDate: string;
  createTraining: (data: Parameters<typeof createSipatEvent>[0]) => ReturnType<typeof createSipatEvent>;
}) {
  const { sipat, stage, loading, busy, dirty, name, days, limit, opensByDay, startDate, saving, naming, latest, sipatRef, setAutoSave, setDays, setSipat, setDirty } = state;

  /**
   * The draft saving itself, quietly: nothing is locked and nothing is checked, the days keep being edited meanwhile.
   * The server takes a half-built draft (days without videos, names filled in). A new training is created on the first one.
   */
  async function saveQuietly(): Promise<string | null> {
    const sent = latest.current;
    const endsOn = endsOnOf(lastDate, limit);
    setAutoSave('saving');
    try {
      if (naming.current) await naming.current;
      let current = sipatRef.current;
      if (!current) {
        const first = sent.days.find(day => day.date)?.date ?? startDate;
        if (!isValidDate(first)) { setAutoSave('idle'); return null; }
        const last = [...sent.days].reverse().find(day => day.date)?.date ?? first;
        current = await createTraining({ title: sent.name.trim() || `SIPAT ${new Date().getFullYear()}`, description: null, startsAt: `${first}T00:00:00.000Z`, endsAt: `${addDays(last, 1)}T00:00:00.000Z` });
        sipatRef.current = current;
        // the address becomes the training's, so a reload opens it; without the router, which would load the page again
        if (isNew) window.history.replaceState(window.history.state, '', `${basePath}/${current.id}`);
      } else if (current.status === 'Draft' && sent.name.trim() && current.title !== sent.name.trim()) {
        current = await updateSipatEvent(current.id, { title: sent.name.trim(), description: current.description, startsAt: current.startsAt, endsAt: current.endsAt });
        sipatRef.current = current;
      }
      const saved = await saveSipatPlan(current.id, withDayWord(sent.days, partWord(sent.days.map(day => day.date))).map(toProgramDay), endsOn, sent.opensByDay);
      // the new days get the ids the server gave them, so the next save updates them instead of adding them again
      const idByKey = new Map(sent.days.map((day, index) => [day.key, saved[index]?.id]));
      setDays(known => known.map(day => (day.id ? day : { ...day, id: idByKey.get(day.key) })));
      current = withPeriod(current, firstDate, lastDate, endsOn);
      sipatRef.current = current;
      setSipat(current);
      // edited while it went: still unsaved, and the next round saves it
      const now = latest.current;
      if (now.days === sent.days && now.name === sent.name && now.limit === sent.limit && now.opensByDay === sent.opensByDay) setDirty(false);
      setAutoSave('saved');
      return current.id;
    } catch {
      setAutoSave('failed');
      return null;
    }
  }

  // a draft saves itself 3 seconds after the last change: one save per pause, never on a timer while nothing changes
  const canAutoSave = !template && !held && stage === 'grid' && !loading && !busy && (sipat === null || sipat.status === 'Draft');
  const saveNow = useEffectEvent(() => {
    if (saving.current) return;
    saving.current = saveQuietly().finally(() => { saving.current = null; });
  });
  useEffect(() => {
    if (!dirty || !canAutoSave) return;
    const timer = window.setTimeout(() => saveNow(), 3000);
    return () => window.clearTimeout(timer);
  }, [dirty, canAutoSave, name, days, limit, opensByDay]);

  return canAutoSave;
}
