import { Check, ChevronsUpDown, MapPin, Plus, Settings2, TriangleAlert } from 'lucide-react';
import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { registryChangedEvent } from '@/api/registry';
import { companyRegistry, forgetCompanyPeople } from '@/collaborators/companyPeople';
import { NO_UNIT, type AudienceTarget, type CompanyRegistry, type Place, type RegistryItem } from '@/api';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { Input } from '@/components/ui/input';
import { useResetOn } from '@/lib/useResetOn';
import { cn } from '@/lib/utils';
import { whole } from '@/lib/format';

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
const wholeName = (mine: boolean) => (mine ? 'As minhas unidades' : 'Empresa inteira');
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
      () => { if (current) setRegistry(null); });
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

/** From this many units on, the list opens with a field to search it. */
const searchFrom = 8;
const lower = (text: string) => text.toLocaleLowerCase('pt-BR');

/**
 * What the company is being looked at through, in the side bar right under the company's name: what is chosen here is
 * what the menu below it shows. It opens a list with how many people each place has; a long name is cut in the button
 * (and whole in its tooltip) and wraps to two lines in the list, which is wider than the bar; many units bring a field
 * to search them. Who coordinates one unit has it fixed here, without a list.
 */
export function UnitMenu({ manageHref, className }: {
  /** Where the units and their sectors are made; for a coordinator, the sectors of their units. */
  manageHref?: string; className?: string;
}) {
  const { place, unit, unplaced, units, people, unplacedCount, mine, active, setPlace } = useUnitScope();
  const [query, setQuery] = useState('');
  if (!active) return null;

  const current = unplaced ? unplacedName : unit?.name ?? wholeName(mine);
  const eyebrow = !mine ? 'Vendo' : units.length === 1 ? 'Sua unidade' : 'Suas unidades';
  const face = <>
    {unplaced
      ? <TriangleAlert aria-hidden="true" className="size-4 shrink-0 text-warning" />
      : <MapPin aria-hidden="true" className={cn('size-4 shrink-0', unit ? 'text-primary' : 'text-muted-foreground')} />}
    <span className="grid min-w-0 flex-1">
      <span className="text-[0.625rem] font-semibold uppercase leading-tight tracking-[0.08em] text-muted-foreground">{eyebrow}</span>
      <span className="truncate text-[0.8125rem] font-semibold leading-snug text-forest" data-no-translate={unit ? true : undefined}>{current}</span>
    </span>
  </>;
  const card = cn('m-0 mb-2 flex min-h-11 w-full min-w-0 items-center gap-2.5 rounded-[0.625rem] border border-edge bg-white px-2.5 py-1.5 text-left', className);
  if (mine && units.length <= 1) return <div aria-label={`${eyebrow}: ${unit?.name ?? 'nenhuma'}`} className={card} role="group" title={unit?.name}>
    {face}
    {manageHref && unit && <Link aria-label={`Setores de ${unit.name}`} title="Setores da unidade" to={manageHref}
      className="-mr-1 grid size-7 shrink-0 place-items-center rounded-md text-muted-foreground transition-colors hover:bg-accent hover:text-primary focus-visible:outline-2 focus-visible:outline-ring">
      <Settings2 aria-hidden="true" className="size-4" />
    </Link>}
  </div>;

  const shown = units.filter(item => lower(item.name).includes(lower(query.trim())));
  const option = (id: Place, name: string, count: number | null, warn = false) => <DropdownMenuItem className="items-start" key={id ?? 'all'} onSelect={() => setPlace(id)}>
    {warn && <TriangleAlert aria-hidden="true" className="mt-0.5 text-warning!" />}
    <span className="min-w-0 flex-1 [overflow-wrap:anywhere] line-clamp-2 leading-snug" data-no-translate={id !== null && id !== NO_UNIT ? true : undefined} title={name}>{name}</span>
    {/* how many people it has: said by the label of the list's numbers, not by the option's name */}
    {count !== null && <span aria-hidden="true" className="shrink-0 text-xs leading-5 tabular-nums text-muted-foreground">{whole(count)}</span>}
    <Check aria-hidden="true" className={cn('mt-0.5', id !== place && 'invisible')} />
  </DropdownMenuItem>;

  return <DropdownMenu modal={false} onOpenChange={open => { if (!open) setQuery(''); }}>
    <DropdownMenuTrigger asChild>
      <button aria-label={`${eyebrow}: ${current}`} title={current} type="button"
        className={cn(card, 'cursor-pointer transition-colors hover:border-edge-strong hover:bg-mist-23 data-[state=open]:border-primary data-[state=open]:bg-accent')}>
        {face}
        <ChevronsUpDown aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />
      </button>
    </DropdownMenuTrigger>
    <DropdownMenuContent align="start" className="flex max-h-[min(26rem,70vh)] w-[min(20rem,calc(100vw-1.5rem))] flex-col p-0">
      {units.length >= searchFrom && <div className="border-b border-border p-1.5">
        {/* typing here is searching, not the menu's own jump-to-letter */}
        <Input aria-label="Buscar unidade" autoFocus onChange={event => setQuery(event.target.value)} onKeyDown={event => { if (event.key !== 'Escape' && event.key !== 'ArrowDown') event.stopPropagation(); }}
          placeholder="Buscar unidade" type="search" value={query} />
      </div>}
      <div className="min-h-0 flex-1 overflow-y-auto p-1">
        {query.trim() === '' && option(null, wholeName(mine), units.length > 0 ? people : null)}
        {shown.map(item => option(item.id, item.name, item.peopleCount))}
        {units.length === 0 && <p className="m-0 px-2.5 py-2 text-[0.8125rem] leading-snug text-muted-foreground">A empresa ainda não tem unidades.</p>}
        {units.length > 0 && shown.length === 0 && <p className="m-0 px-2.5 py-2 text-[0.8125rem] text-muted-foreground">Nenhuma unidade com esse nome.</p>}
        {/* apart from the units, because it is none of them */}
        {unplacedCount > 0 && query.trim() === '' && <div className="mt-1 border-t border-border pt-1">{option(NO_UNIT, unplacedName, unplacedCount, true)}</div>}
      </div>
      {manageHref && <div className="border-t border-border p-1">
        <DropdownMenuItem asChild>
          <Link className="font-semibold text-primary no-underline" to={manageHref}>
            {units.length === 0 && !mine ? <Plus aria-hidden="true" /> : <Settings2 aria-hidden="true" />}
            {mine ? 'Setores das unidades' : units.length === 0 ? 'Criar unidades' : 'Unidades e setores'}
          </Link>
        </DropdownMenuItem>
      </div>}
    </DropdownMenuContent>
  </DropdownMenu>;
}
