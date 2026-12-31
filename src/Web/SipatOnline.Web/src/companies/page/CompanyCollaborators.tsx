import { Search, UserPlus } from 'lucide-react';
import type { PlatformCompanyOverview } from '@/api';
import { personKind, personStep } from '@/collaborators/person/personStep';
import { personView } from '@/collaborators/person/personView';
import UnplacedNotice from '@/collaborators/UnplacedNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { EmptyState } from '@/components/ui/page';
import { Pagination } from '@/components/ui/pagination';
import LoadingState from '@/components/LoadingState';
import { DrillPanel } from '@/drill/DrillPanel';
import { useDrill } from '@/drill/useDrill';
import { unplacedName, useUnitScope } from '@/trainings/audience/unitScope';
import CompanyEmployeesTable from './CompanyEmployeesTable';
import CompanySelectionBar from './CompanySelectionBar';
import PeopleLimitButton from '@/companies/plan/PeopleLimitButton';
import type { useCompanyEmployees } from './useCompanyEmployees';
import type { useCompanyTasks } from './useCompanyTasks';

type Props = {
  companyId: string;
  overview: PlatformCompanyOverview | null;
  onCompanyChanged: () => void;
  list: ReturnType<typeof useCompanyEmployees>;
  tasks: ReturnType<typeof useCompanyTasks>;
};

/** The company's collaborators, of the unit chosen in the sidebar: how many, the filters, the selection and the list. */
export default function CompanyCollaborators({ companyId, overview, onCompanyChanged, list, tasks }: Props) {
  const { unit, unplaced, units } = useUnitScope();
  const { page, size, setSize, sort, searchInput, setSearchInput, search, includeInactive, setIncludeInactive, offset, setOffset, isLoading, error, selected, setSelected } = list;
  const drill = useDrill();
  const participantCount = page?.totalCount ?? overview?.employeeCount ?? 0;
  // whose number it is, when it is not the whole company's
  const placeName = unplaced ? unplacedName : unit?.name;

  return (
    <section aria-labelledby="company-participants-title" className="grid gap-4">
      <UnplacedNotice onPlaced={(message) => tasks.accountsChanged(message)} />
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="m-0 text-lg font-semibold tracking-tight" id="company-participants-title">
          Colaboradores <span className="font-normal text-muted-foreground tabular-nums">· {placeName && <><span data-no-translate={unplaced ? undefined : true}>{placeName}</span> · </>}{participantCount.toLocaleString('pt-BR')}</span>
        </h2>
        <div className="flex flex-wrap items-center gap-2">
          {overview && <PeopleLimitButton company={overview} onChanged={onCompanyChanged} />}
          <Button onClick={() => tasks.setImporting(true)} size="sm" variant="outline"><UserPlus /> Adicionar colaboradores</Button>
        </div>
      </div>
      <ErrorNote>{error}</ErrorNote>
      <div aria-label="Filtros de colaboradores" className="flex flex-wrap items-center justify-between gap-3" role="group">
        <label className="relative flex min-w-0 flex-[1_1_20rem] items-center text-muted-foreground sm:max-w-sm">
          <Search className="pointer-events-none absolute left-3 size-4" />
          <Input aria-label="Buscar por nome ou login" className="pl-9" placeholder="Buscar por nome ou login" type="search"
            value={searchInput} onChange={(event) => setSearchInput(event.target.value)} />
        </label>
        <label className="m-0 flex cursor-pointer items-center gap-2 text-sm text-muted-foreground">
          <input checked={includeInactive} className="size-4 accent-primary" type="checkbox"
            onChange={(event) => { setOffset(0); setIncludeInactive(event.target.checked); }} />
          Incluir inativos
        </label>
      </div>
      {selected.size > 0 && <CompanySelectionBar
        busy={tasks.isChangingStatus}
        employees={page?.items}
        onAccounts={(kind) => tasks.setAccountAction({ kind, people: tasks.chosen() })}
        onClear={() => setSelected(new Set())}
        onDelegate={tasks.setDelegating}
        onEveryone={() => void tasks.selectEveryone()}
        onStatus={(isActive) => void tasks.changeStatus(isActive)}
        selected={selected}
        total={page?.totalCount ?? 0}
      />}

      {isLoading ? (
        <LoadingState>Carregando colaboradores...</LoadingState>
      ) : page && page.items.length > 0 ? (
        <>
          <CompanyEmployeesTable
            employees={page.items}
            hasUnits={units.length > 0}
            onDelegate={tasks.setDelegating}
            onDelete={(employee) => tasks.setAccountAction({ kind: 'delete', people: [employee] })}
            onPromote={(employee) => tasks.setAccountAction({ kind: 'promote', people: [employee] })}
            onSelected={setSelected}
            onView={id => drill.open(personStep(id))}
            selected={selected}
            sort={sort}
          />
          <Pagination busy={isLoading} label="Paginação de colaboradores" onPage={(next) => setOffset(next * size)} onSize={setSize} page={Math.floor(offset / size)} size={size} total={page.totalCount} />
        </>
      ) : (
        <EmptyState title={search ? 'Nenhum colaborador encontrado. Tente outro nome ou login.' : 'Nenhum colaborador para exibir.'} />
      )}
      <DrillPanel drill={drill} views={{ [personKind]: id => personView(id, { known: page?.items.find(employee => employee.id === id), companyId }) }} />
    </section>
  );
}
