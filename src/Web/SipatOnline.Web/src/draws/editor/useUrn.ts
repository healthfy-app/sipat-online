import { useEffect, useState, type Dispatch, type SetStateAction } from 'react';
import { previewDraw, type Draw, type DrawChances, type DrawPreview, type DrawRule } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';
import { unitKey } from './drawUnits';
import type { When } from './DrawWhen';

/** Who the server would put in the urn with these choices, and the units marked to go in. */
export function useUrn({ trainingId, draw, rule, chances, when, setWhen, setState }: {
  trainingId: string;
  draw: Draw | null;
  rule: DrawRule;
  chances: DrawChances;
  when: When;
  setWhen: Dispatch<SetStateAction<When>>;
  setState: (state: { busy: boolean; failure: string }) => void;
}) {
  const [preview, setPreview] = useState<DrawPreview | null>(null);
  const [marked, setMarked] = useState<Set<string> | null>(null);

  // set ahead on a day, the urn counts the days up to that one; by hand, all of them
  const countedDay = when.now ? null : when.dayId;
  useEffect(() => {
    let current = true;
    previewDraw(trainingId, rule, chances, countedDay ?? undefined).then(next => {
      if (!current) return;
      setPreview(next);
      // a draw being changed starts with its own units; a new one with all of them
      setMarked(previous => previous ?? new Set(draw && draw.unitIds.length > 0 ? draw.unitIds : next.units.map(unit => unitKey(unit.unitId))));
      // a day taken out of the training since: the draw goes back to having none
      setWhen(previous => (previous.dayId && !next.days.some(day => day.id === previous.dayId) ? { ...previous, dayId: null } : previous));
    }, failure => current && setState({ busy: false, failure: getErrorMessage(failure, 'Não foi possível contar a urna.') }));
    return () => { current = false; };
  }, [trainingId, rule, chances, countedDay, draw, setWhen, setState]);

  const toggle = (key: string) => setMarked(previous => {
    const next = new Set(previous);
    if (next.has(key)) next.delete(key); else next.add(key);
    return next;
  });

  return { preview, marked, toggle };
}
