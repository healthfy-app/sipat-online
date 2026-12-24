import { Search } from 'lucide-react';
import { NO_UNIT, type CompanyLevel, type CompanyRegistry } from '@/api';
import { Button } from '@/components/ui/button';
import { Input, NativeSelect } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import { unplacedName } from '@/trainings/audience/unitScope';
import { filters, levelFilters, type ListFilter } from './collaboratorsLists';
import type { PlacementFilter } from './profileFilter';

/** The filters above the list, with how many it shows and who is out of the training chosen. */
export default function CollaboratorFilters({
  search, onSearch, filter, onFilter, levelFilter, onLevel, unitFilter, onUnit, sectorFilter, onSector, registry, hasLevels, unitAtTheTop, narrowed, onClear, shown, outside, showOutside, onToggleOutside,
}: {
  search: string; onSearch: (value: string) => void; filter: ListFilter; onFilter: (value: ListFilter) => void;
  levelFilter: CompanyLevel | 'all'; onLevel: (value: CompanyLevel | 'all') => void;
  unitFilter: PlacementFilter; onUnit: (value: PlacementFilter) => void; sectorFilter: PlacementFilter; onSector: (value: PlacementFilter) => void;
  /** Null hides the unit and sector filters: who is where could not be read. */
  registry: CompanyRegistry | null; hasLevels: boolean;
  /** The unit is chosen on the switch at the top, so it has no filter here. */
  unitAtTheTop: boolean; narrowed: boolean; onClear: () => void;
  /** Absent while the list is being read. */
  shown: { visible: number; total: number } | undefined;
  /** How many do not receive the training chosen. */
  outside: number; showOutside: boolean; onToggleOutside: () => void;
}) {
  return (
    <section aria-label="Filtros" className="flex flex-wrap items-center gap-3">
      <label className="relative flex min-w-0 flex-[1_1_16rem] items-center text-muted-foreground sm:max-w-sm">
        <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
        <Input aria-label="Buscar por nome ou login" className="pl-9" onChange={event => onSearch(event.target.value)} placeholder="Buscar por nome ou login" type="search" value={search} />
      </label>
      <NativeSelect aria-label="Situação" className="w-auto min-w-44" onChange={event => onFilter(event.target.value as ListFilter)} value={filter}>
        {filters.map(item => <option key={item.value} value={item.value}>{item.label}</option>)}
      </NativeSelect>
      {hasLevels && <NativeSelect aria-label="Papel" className={cn('w-auto min-w-40', levelFilter !== 'all' && 'border-primary bg-accent font-semibold text-primary')} onChange={event => onLevel(event.target.value as CompanyLevel | 'all')} value={levelFilter}>
        {levelFilters.map(item => <option key={item.value} value={item.value}>{item.label}</option>)}
      </NativeSelect>}
      {/* unit and sector are always there: a company that has none yet sees where they would be, and how to add them */}
      {registry && !unitAtTheTop && <NativeSelect aria-label="Filtrar por unidade" className={cn('w-auto min-w-44', unitFilter !== 'all' && 'border-primary bg-accent font-semibold text-primary')} onChange={event => onUnit(event.target.value)} value={unitFilter}>
        <option value="all">Todas as unidades</option>
        {registry.units.length === 0
          ? <option disabled value="empty">Nenhuma unidade cadastrada</option>
          : <>
            <option value={NO_UNIT}>{unplacedName}</option>
            {registry.units.map(item => <option data-no-translate key={item.id} value={item.id}>{item.name}</option>)}
          </>}
      </NativeSelect>}
      {registry && <NativeSelect aria-label="Filtrar por setor" className={cn('w-auto min-w-44', sectorFilter !== 'all' && 'border-primary bg-accent font-semibold text-primary')} onChange={event => onSector(event.target.value)} value={sectorFilter}>
        <option value="all">Todos os setores</option>
        {registry.sectors.length === 0
          ? <option disabled value="empty">Nenhum setor cadastrado</option>
          : <>
            <option value="none">Sem setor</option>
            {registry.sectors.map(item => <option data-no-translate key={item.id} value={item.id}>{item.name}</option>)}
          </>}
      </NativeSelect>}
      {narrowed && <Button onClick={onClear} size="sm" variant="ghost">Limpar</Button>}
      {shown !== undefined && <span aria-live="polite" className="ml-auto text-sm tabular-nums text-muted-foreground max-sm:ml-0">
        {narrowed ? `${shown.visible} de ${shown.total}` : `${shown.visible} ${shown.visible === 1 ? 'colaborador' : 'colaboradores'}`}
      </span>}
      {outside > 0 && filter !== 'no-tracks' && <span className="inline-flex items-center gap-1 text-sm text-muted-foreground">
        {showOutside ? `Com ${outside.toLocaleString('pt-BR')} que não ${outside === 1 ? 'recebe' : 'recebem'}` : `mais ${outside.toLocaleString('pt-BR')} não ${outside === 1 ? 'recebe' : 'recebem'}`}
        <Button onClick={onToggleOutside} size="sm" variant="ghost">{showOutside ? 'Esconder' : 'Mostrar'}</Button>
      </span>}
    </section>
  );
}
