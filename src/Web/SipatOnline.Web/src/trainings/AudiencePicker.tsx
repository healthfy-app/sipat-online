import { CirclePlus } from 'lucide-react';
import { useEffect, useMemo, useRef, useState } from 'react';
import { addRegistryItems, countAudience, type AudienceTarget, type CompanyRegistry, type ParticipantProfile, type RegistryItem } from '@/api';
import { Input } from '@/components/ui/input';
import { pluralize } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import UnitTree, { SectorChip, toggleSectorIn, toggleUnitIn } from './UnitTree';
import { getErrorMessage } from '@/lib/errorMessage';

const people = (count: number) => pluralize(count, 'pessoa', 'pessoas');
const lower = (text: string) => text.toLocaleLowerCase('pt-BR');
const noProfiles: readonly ParticipantProfile[] = [];

/** The units marked, each with the sectors it is narrowed to (none: the whole unit). */
function unitsOf(targets: readonly AudienceTarget[]): Map<string, Set<string>> {
  const map = new Map<string, Set<string>>();
  for (const target of targets) {
    if (!target.unitId) continue;
    const sectors = map.get(target.unitId) ?? new Set<string>();
    if (target.sectorId) sectors.add(target.sectorId);
    map.set(target.unitId, sectors);
  }
  // a unit named whole says it all, even beside one of its sectors
  for (const target of targets) if (target.unitId && !target.sectorId) map.set(target.unitId, new Set());
  return map;
}

/**
 * Who a training is for, to be chosen: the whole company, or some units, each all of it unless narrowed to some of its
 * sectors (the HR of Minas, the IT of São Paulo); a sector can also be marked for every unit. A unit that is missing is
 * made right here. Nothing is marked until someone marks it: `onChange` gets null while it is not said, so a training
 * never goes to everyone by accident. Who coordinates units chooses only among them.
 */
export default function AudiencePicker({ value, registry, profiles = noProfiles, disabled = false, whole = true, canCreate = true, onChange, onRegistryChanged, onBusy }: {
  /** What it starts on; null: nothing said yet. */
  value: AudienceTarget[] | null;
  registry: CompanyRegistry;
  /** Where each person is, to say how many of a unit are in each sector. */
  profiles?: readonly ParticipantProfile[];
  disabled?: boolean;
  /** False for who reaches only some units: there is no whole company, nor a sector in every unit, to choose. */
  whole?: boolean;
  canCreate?: boolean;
  onChange: (targets: AudienceTarget[] | null) => void;
  onRegistryChanged?: (registry: CompanyRegistry) => void;
  onBusy?: (busy: boolean) => void;
}) {
  const [mode, setMode] = useState<'company' | 'choose' | null>(!whole ? 'choose' : value === null ? null : value.length > 0 ? 'choose' : 'company');
  const [units, setUnits] = useState(() => unitsOf(value ?? []));
  const [everywhere, setEverywhere] = useState(() => new Set((value ?? []).flatMap(target => !target.unitId && target.sectorId ? [target.sectorId] : [])));
  const [query, setQuery] = useState('');
  const [creating, setCreating] = useState(false);
  const [error, setError] = useState('');
  const [count, setCount] = useState<{ receiving: number; leftOutUnplaced: number } | null>(null);

  const choosing = mode === 'choose';
  const marked = useMemo<AudienceTarget[]>(() => {
    const order = (items: RegistryItem[], ids: Iterable<string>) => { const wanted = new Set(ids); return items.filter(item => wanted.has(item.id)).map(item => item.id); };
    return [
      ...order(registry.units, units.keys()).flatMap((unitId): AudienceTarget[] => {
        const sectors = order(registry.sectors, units.get(unitId) ?? []);
        return sectors.length === 0 ? [{ unitId, sectorId: null }] : sectors.map(sectorId => ({ unitId, sectorId }));
      }),
      ...(whole ? order(registry.sectors, everywhere).map(sectorId => ({ unitId: null, sectorId })) : []),
    ];
  }, [units, everywhere, registry, whole]);
  const said = mode === 'company' ? [] : choosing && marked.length > 0 ? marked : null;
  const key = said === null ? null : JSON.stringify(said);

  // what is said goes up when it changes, and not when the page above is drawn again
  const report = useRef(onChange);
  report.current = onChange;
  const first = useRef(true);
  useEffect(() => {
    if (first.current) { first.current = false; return; }
    report.current(key === null ? null : JSON.parse(key) as AudienceTarget[]);
  }, [key]);

  // the count follows what is marked, a moment after the last tap
  useEffect(() => {
    if (key === null) { setCount(null); return; }
    let current = true;
    const timer = setTimeout(() => {
      countAudience({ targets: JSON.parse(key) as AudienceTarget[] }).then(result => { if (current) setCount(result); }, () => { if (current) setCount(null); });
    }, 250);
    return () => { current = false; clearTimeout(timer); };
  }, [key]);

  const inSector = (unitId: string | null, sectorId: string) => profiles.filter(person => person.sectorId === sectorId && (unitId === null || person.unitId === unitId)).length;
  const toggleEverywhere = (sectorId: string) => setEverywhere(current => { const next = new Set(current); if (!next.delete(sectorId)) next.add(sectorId); return next; });

  const needle = query.trim().replace(/\s+/g, ' ');
  // a unit or sector put away shows only while the training still names it
  const shownUnits = registry.units.filter(unit => (unit.isActive || units.has(unit.id)) && lower(unit.name).includes(lower(needle)));
  const sectorsOf = (chosen: ReadonlySet<string>) => registry.sectors.filter(sector => sector.isActive || chosen.has(sector.id));
  const offersNew = canCreate && needle.length > 0 && !registry.units.some(unit => lower(unit.name) === lower(needle));

  async function createUnit() {
    setCreating(true); onBusy?.(true); setError('');
    try {
      const next = await addRegistryItems('units', [needle]);
      onRegistryChanged?.(next);
      const made = next.units.find(unit => lower(unit.name) === lower(needle));
      if (made) setUnits(current => new Map(current).set(made.id, new Set()));
      setQuery('');
    } catch (failure) { setError(getErrorMessage(failure)); } finally { setCreating(false); onBusy?.(false); }
  }

  const option = (value: 'company' | 'choose', label: string, hint: string) => <label className={cn('m-0 flex flex-1 cursor-pointer items-start gap-2.5 rounded-lg border px-3 py-2.5 text-sm transition-colors',
    mode === value ? 'border-primary bg-accent' : 'border-border hover:bg-muted')}>
    <input aria-label={label} checked={mode === value} className="mt-0.5 size-4 shrink-0 accent-[var(--brand-primary)]" disabled={disabled} name="audience-mode" onChange={() => setMode(value)} type="radio" />
    <span className="grid gap-0.5"><strong className="font-semibold">{label}</strong><span className="text-xs text-muted-foreground">{hint}</span></span>
  </label>;

  return <div className="grid gap-4">
    {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
    {whole && <div className="flex gap-2 max-[640px]:flex-col" role="radiogroup" aria-label="Para quem">
      {option('company', 'Empresa inteira', 'Todos os colaboradores, de qualquer unidade.')}
      {option('choose', 'Escolher unidades e setores', 'Só quem é das unidades e dos setores marcados.')}
    </div>}

    {choosing && <>
      {(canCreate || registry.units.length > 5) && <Input aria-label={canCreate ? 'Buscar ou criar unidade' : 'Buscar unidade'} disabled={disabled} onChange={event => setQuery(event.target.value)}
        onKeyDown={event => { if (event.key === 'Enter') { event.preventDefault(); if (offersNew && shownUnits.length === 0 && !creating) void createUnit(); } }}
        placeholder={canCreate ? 'Buscar ou criar unidade' : 'Buscar unidade'} type="search" value={query} />}
      <div className="grid max-h-[42vh] content-start gap-1 overflow-y-auto rounded-md border border-border p-1.5">
        {offersNew && <button className="m-0 flex min-h-10 cursor-pointer items-center gap-2.5 rounded-md border-0 bg-accent px-2 py-2 text-left text-sm font-semibold text-primary hover:bg-accent/70 disabled:cursor-default disabled:opacity-60"
          disabled={creating || disabled} onClick={() => void createUnit()} type="button">
          <CirclePlus aria-hidden="true" className="size-4 shrink-0" />
          <span className="min-w-0 truncate">{creating ? 'Criando...' : <>Criar unidade “{needle}”</>}</span>
        </button>}
        {shownUnits.length === 0 && !offersNew && <p className="m-0 p-3 text-sm text-muted-foreground">
          {registry.units.length === 0 ? 'A empresa ainda não tem unidades. Digite o nome de uma para criar.' : 'Nada encontrado.'}
        </p>}
        <UnitTree choice={units} disabled={disabled} onToggleSector={(unitId, sectorId) => setUnits(current => toggleSectorIn(current, unitId, sectorId))}
          onToggleUnit={unitId => setUnits(current => toggleUnitIn(current, unitId))} registry={registry} sectorCount={inSector} units={shownUnits} />
      </div>
      {whole && sectorsOf(everywhere).length > 0 && <div className="grid gap-1.5">
        <p className="m-0 text-[0.8125rem] font-medium" id="audience-everywhere">Em todas as unidades</p>
        <div aria-labelledby="audience-everywhere" className="flex flex-wrap gap-1.5" role="group">
          {sectorsOf(everywhere).map(sector => <SectorChip count={inSector(null, sector.id)} disabled={disabled} key={sector.id} name={sector.name}
            onClick={() => toggleEverywhere(sector.id)} pressed={everywhere.has(sector.id)} />)}
        </div>
      </div>}
    </>}

    <p aria-live="polite" className="m-0 min-h-5 text-sm">
      {mode === null
        ? <span className="text-muted-foreground">Escolha para quem é o treinamento.</span>
        : said === null
          ? <span className="text-muted-foreground">Marque pelo menos uma unidade ou um setor.</span>
          : count && <>
            <strong>{people(count.receiving)} {count.receiving === 1 ? 'vai' : 'vão'} receber</strong>
            {count.leftOutUnplaced > 0 && <span className="text-muted-foreground"> · {people(count.leftOutUnplaced)} sem unidade ou setor não {count.leftOutUnplaced === 1 ? 'vai' : 'vão'} receber</span>}
          </>}
    </p>
  </div>;
}
