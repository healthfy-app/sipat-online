import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { NO_UNIT, type CompanyLevel } from '@/api';
import type { useUnitScope } from '@/trainings/audience/unitScope';
import { filters, type ListFilter } from './collaboratorsLists';
import type { PlacementFilter } from './profileFilter';

/** What the person asked of the list: the search and the filters above it. */
export function useCollaboratorFilters(unitScope: ReturnType<typeof useUnitScope>) {
  const [params] = useSearchParams();
  const [search, setSearch] = useState('');
  const [filter, setFilter] = useState<ListFilter>(() => filters.find(item => item.value === params.get('status'))?.value ?? 'active');
  // the unit (or "sem unidade") comes from the switch at the top; its own filter is there only while that cannot be read
  const [ownUnitFilter, setOwnUnitFilter] = useState<PlacementFilter>('all');
  const unitFilter: PlacementFilter = unitScope.active ? unitScope.place ?? 'all' : ownUnitFilter;
  const setUnitFilter = (value: PlacementFilter) => {
    if (unitScope.active && value === NO_UNIT) unitScope.setPlace(NO_UNIT);
    else setOwnUnitFilter(value);
  };
  const [sectorFilter, setSectorFilter] = useState<PlacementFilter>('all');
  const [levelFilter, setLevelFilter] = useState<CompanyLevel | 'all'>('all');
  const narrowed = search.trim() !== '' || filter !== 'active' || (!unitScope.active && ownUnitFilter !== 'all') || sectorFilter !== 'all' || levelFilter !== 'all';
  const clear = () => { setSearch(''); setFilter('active'); setOwnUnitFilter('all'); setSectorFilter('all'); setLevelFilter('all'); };

  return { search, setSearch, filter, setFilter, unitFilter, setUnitFilter, sectorFilter, setSectorFilter, levelFilter, setLevelFilter, narrowed, clear };
}
