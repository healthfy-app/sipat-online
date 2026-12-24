import { useEffect, useRef, useState } from 'react';
import type { Place } from '../api';
import type { UnitGroup } from './units/byUnit';
import { groupLabels, peopleOf } from './units/unitGroups';
import type { Standing } from './whereAreThey';

/** What the list of people shows: a step of "Onde as pessoas estão" or a group ("group:behind"). */
export function usePeopleFilter(standing: Standing | null, trainingId: string | null, place: Place) {
  const [filterKey, setFilterKey] = useState<string | null>(null);
  // another training or unit is another list of people
  useEffect(() => setFilterKey(null), [trainingId, place]);
  const steps = standing?.steps ?? [];
  const filter = (() => {
    if (!filterKey || !standing) return null;
    const group = filterKey.startsWith('group:') ? filterKey.slice(6) as UnitGroup : null;
    const chosen = group ? { label: groupLabels(standing)[group], people: peopleOf(standing, group) } : steps.find(item => item.key === filterKey);
    return chosen && chosen.people.size > 0 ? { key: filterKey, label: chosen.label, people: chosen.people } : null;
  })();
  const peopleRef = useRef<HTMLDivElement>(null);
  const chooseFilter = (key: string | null) => {
    setFilterKey(key);
    if (key) peopleRef.current?.scrollIntoView?.({ behavior: 'smooth', block: 'start' });
  };
  const toggleFilter = (key: string) => chooseFilter(filter?.key === key ? null : key);
  return { steps, filter, selected: filter?.key ?? null, peopleRef, chooseFilter, toggleFilter, clearFilter: () => setFilterKey(null) };
}
