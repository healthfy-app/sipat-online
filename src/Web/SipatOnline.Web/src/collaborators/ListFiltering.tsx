import { Link } from 'react-router-dom';
import type { CompanyRegistry } from '@/api';
import type { useUnitScope } from '@/trainings/audience/unitScope';
import CollaboratorFilters from './CollaboratorFilters';
import type { useCollaboratorFilters } from './useCollaboratorFilters';
import type { useListedCollaborators } from './useListedCollaborators';

/** The filters over the list, and the way to the registry for a company that has no unit or sector to filter by. */
export function ListFiltering({ filters, listed, unitScope, registry, hasLevels, read }: {
  filters: ReturnType<typeof useCollaboratorFilters>; listed: ReturnType<typeof useListedCollaborators>; unitScope: ReturnType<typeof useUnitScope>;
  /** Null while who is where cannot be told. */
  registry: CompanyRegistry | null; hasLevels: boolean;
  /** The people were read, so there are numbers to show. */
  read: boolean;
}) {
  return <>
    <CollaboratorFilters
      filter={filters.filter}
      hasLevels={hasLevels}
      levelFilter={filters.levelFilter}
      narrowed={filters.narrowed}
      onClear={filters.clear}
      onFilter={filters.setFilter}
      onLevel={filters.setLevelFilter}
      onSearch={filters.setSearch}
      onSector={filters.setSectorFilter}
      onToggleOutside={() => listed.setShowOutside(!listed.showOutside)}
      onUnit={filters.setUnitFilter}
      outside={listed.outside}
      registry={registry}
      search={filters.search}
      sectorFilter={filters.sectorFilter}
      showOutside={listed.showOutside}
      shown={read ? { visible: listed.visible, total: listed.total } : undefined}
      unitAtTheTop={unitScope.active}
      unitFilter={filters.unitFilter}
    />
    {registry && !unitScope.mine && registry.units.length === 0 && registry.sectors.length === 0 && <p className="-mt-1 m-0 text-[0.8125rem] text-muted-foreground">
      Para acompanhar por unidade e setor, <Link className="font-semibold text-primary underline-offset-2 hover:underline" to="/admin/cadastro">cadastre as unidades e os setores da empresa</Link>.
    </p>}
  </>;
}
