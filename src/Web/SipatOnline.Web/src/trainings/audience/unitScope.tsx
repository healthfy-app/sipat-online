import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { registryChangedEvent } from '@/api/registry';
import { companyRegistry, forgetCompanyPeople } from '@/collaborators/companyPeople';
import { NO_UNIT, type AudienceTarget, type CompanyRegistry, type Place, type RegistryItem } from '@/api';
import { useResetOn } from '@/lib/useResetOn';

/**
 * Whose people the company's pages are about, chosen once at the top and followed by all of them: trainings,
 * collaborators, the overview. It starts on the whole company. A unit shows only its people, and what is made while it
 * is chosen (a collaborator, a training) is made in it. Who has no unit is of none of them: they show in the whole
 * company and in a place of their own.
 */
export interface UnitScope {
  /** A unit (its id), who has none (`NO_UNIT`), or everyone (null). */
  place: Place;
  /** The unit chosen, when it is one. */
  unitId: string | null;
  unit: RegistryItem | null;
  /** "Sem unidade" is chosen. */
  unplaced: boolean;
  /** The active units: the company's, or the ones of who is looking. */
  units: RegistryItem[];
  /** How many collaborators with access there are, and how many of them are of no unit. */
  people: number;
  unplacedCount: number;
  /** Who is looking reaches only the units listed (a coordinator): there is no whole company nor "Sem unidade" for them. */
  mine: boolean;
  /** True once the units are known: the switcher shows and the pages follow it. */
  active: boolean;
  setPlace: (place: Place) => void;
}

const everything: UnitScope = { place: null, unitId: null, unit: null, unplaced: false, units: [], people: 0, unplacedCount: 0, mine: false, active: false, setPlace: () => undefined };
const Context = createContext<UnitScope>(everything);

/** What "no unit chosen" is called: the whole company, or the units of who is looking. */
export const wholeName = (mine: boolean) => (mine ? 'As minhas unidades' : 'Empresa inteira');
export const unplacedName = 'Sem unidade';

export { registryChangedEvent };
/** Many changes in a row (people inactivated one by one) read the registry once, a moment after the last. */
const settleDelay = 250;

const storageKey = (scopeKey: string) => `sipat:unit:${scopeKey}`;
const read = (scopeKey: string) => { try { return localStorage.getItem(storageKey(scopeKey)); } catch { return null; } };
const write = (scopeKey: string, place: Place) => {
  try { if (place === null) localStorage.removeItem(storageKey(scopeKey)); else localStorage.setItem(storageKey(scopeKey), place); } catch { /* no storage: the choice lasts while the page is open */ }
};

export function UnitScopeProvider({ scopeKey, companyId, enabled, mine = false, reaches = '', children }: {
  /** Whose units these are (the company's key): each company remembers its own choice. */
  scopeKey: string;
  /** The company the operation is looking at from its own area, when it is not inside the company. */
  companyId?: string;
  /** False where no company is being managed (the participant's pages, the operation's own): nothing is read. */
  enabled: boolean;
  /** Who is looking coordinates the units the server lists, and reaches no other. */
  mine?: boolean;
  /** The units they reach: one delegated or taken meanwhile, and the list is read again. */
  reaches?: string;
  children: ReactNode;
}) {
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  const [chosen, setChosen] = useState<Place>(() => read(scopeKey));

  useEffect(() => { setChosen(read(scopeKey)); setRegistry(null); }, [scopeKey]);
  // a unit delegated or taken by someone else: what was kept of the registry does not count
  const reached = useRef(reaches);
  useEffect(() => {
    if (reached.current !== reaches) { reached.current = reaches; forgetCompanyPeople(); }
    if (!enabled) { setRegistry(null); return; }
    let current = true;
    let timer = 0;
    const load = () => companyRegistry(companyId).then(
      loaded => { if (current) setRegistry(Array.isArray(loaded?.units) ? loaded : null); },
      // a reading that fails keeps what is on the screen: the unit chosen does not turn into the whole company
      () => undefined);
    const reload = () => { window.clearTimeout(timer); timer = window.setTimeout(() => void load(), settleDelay); };
    void load();
    window.addEventListener(registryChangedEvent, reload);
    return () => { current = false; window.clearTimeout(timer); window.removeEventListener(registryChangedEvent, reload); };
  }, [enabled, companyId, scopeKey, reaches]);

  const units = useMemo(() => (registry?.units ?? []).filter(unit => unit.isActive), [registry]);
  const unplacedCount = mine ? 0 : registry?.unplaced ?? 0;
  // a unit remembered that is gone or was put away, or nobody without one any more: back to everything, instead of pages that show nothing
  const known = chosen === null || (chosen === NO_UNIT ? unplacedCount > 0 : units.some(unit => unit.id === chosen));
  useEffect(() => {
    if (registry && !known) { setChosen(null); write(scopeKey, null); }
  }, [registry, known, scopeKey]);

  const setPlace = useCallback((place: Place) => { setChosen(place); write(scopeKey, place); }, [scopeKey]);
  const value = useMemo<UnitScope>(() => {
    const active = registry !== null;
    // a coordinator of one unit has nothing to choose: it is always that one
    const place = !active ? null : mine && units.length === 1 ? units[0].id : known ? chosen : null;
    const unit = units.find(item => item.id === place) ?? null;
    return { place, unit, unitId: unit?.id ?? null, unplaced: place === NO_UNIT, units, people: registry?.people ?? 0, unplacedCount, mine, active, setPlace };
  }, [registry, units, chosen, known, unplacedCount, mine, setPlace]);
  return <Context.Provider value={value}>{children}</Context.Provider>;
}

export const useUnitScope = () => useContext(Context);

/**
 * Calls `reset` in the render where the unit at the top (or one of `also`) changes, before the effects: a paged list goes
 * back to its first page and asks the server once, not with the old page first.
 */
export function usePlaceReset(reset: () => void, also: readonly unknown[] = []) {
  useResetOn([useUnitScope().place, ...also], reset);
}

/**
 * Whether a training shows in what is chosen at the top: with a unit, the ones for the whole company, for that unit, or
 * for a sector of every unit; with "Sem unidade", the ones someone of no unit can receive.
 */
export function trainingInPlace(training: { targets?: readonly AudienceTarget[] } | undefined, place: Place): boolean {
  const targets = training?.targets ?? [];
  if (place === null || targets.length === 0) return true;
  return targets.some(target => target.unitId === null || target.unitId === place);
}

/** A test of "is this person of what is chosen at the top": everyone is, in the whole company. */
export function inPlace(profiles: ReadonlyMap<string, { unitId: string | null }>, place: Place): (personId: string) => boolean {
  return personId => place === null || (place === NO_UNIT ? !profiles.get(personId)?.unitId : profiles.get(personId)?.unitId === place);
}
