import { useEffect, useMemo, useRef, useState } from 'react';
import { countAudience, type AudienceTarget, type CompanyRegistry, type RegistryItem } from '@/api';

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

/** What was marked of who a training is for, what that says (null while nothing is said) and how many people receive it. */
export function useAudienceChoice({ value, registry, whole, onChange }: {
  value: AudienceTarget[] | null; registry: CompanyRegistry; whole: boolean; onChange: (targets: AudienceTarget[] | null) => void;
}) {
  const [mode, setMode] = useState<'company' | 'choose' | null>(!whole ? 'choose' : value === null ? null : value.length > 0 ? 'choose' : 'company');
  const [units, setUnits] = useState(() => unitsOf(value ?? []));
  const [everywhere, setEverywhere] = useState(() => new Set((value ?? []).flatMap(target => !target.unitId && target.sectorId ? [target.sectorId] : [])));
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

  return { mode, setMode, choosing, units, setUnits, everywhere, setEverywhere, said, count };
}
