import { CalendarClock, Search } from 'lucide-react';
import { useMemo, useState, type ReactNode } from 'react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { EmptyState } from '@/components/ui/page';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { SortHead, useSort } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { finder } from '@/lib/search';
import { cn } from '@/lib/utils';
import CompanyAvatar from './CompanyAvatar';
import { RenewalsMark, StageBadge } from './LifecycleCard';
import { stageLooks, termOf, type LifeCompany } from './lifecycleLook';
import { stages, type Stage } from './lifecycleStage';

type SortKey = 'name' | 'stage' | 'until' | 'renewals';

const order = (life: LifeCompany) => stages.indexOf(life.stage);
// no term comes after every date, in either direction of the column
const untilOf = (life: LifeCompany) => life.company.accessUntil ?? '9999-12-31';
const compare: Record<SortKey, (a: LifeCompany, b: LifeCompany) => number> = {
  name: (a, b) => a.company.name.localeCompare(b.company.name, 'pt-BR'),
  stage: (a, b) => order(a) - order(b),
  until: (a, b) => untilOf(a).localeCompare(untilOf(b)),
  renewals: (a, b) => (a.company.renewals ?? 0) - (b.company.renewals ?? 0),
};

/**
 * Every company with its stage: the badge in the colour of its box, until when it is open, how many times it renewed, and
 * "Prazo de uso". A stage chosen here or on a box of the flow shows only its companies.
 */
export default function LifecycleList({ lives, stage, onStage, onOpen, onAccess }: {
  lives: LifeCompany[]; stage: Stage | null; onStage: (stage: Stage | null) => void;
  onOpen: (life: LifeCompany) => void; onAccess: (life: LifeCompany) => void;
}) {
  const [query, setQuery] = useState('');
  const sorting = useSort<SortKey>('stage', 'ascending', key => (key === 'renewals' ? 'descending' : 'ascending'));
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  const sort = { ...sorting, by: (key: SortKey) => { sorting.by(key); setPage(0); } };

  const found = useMemo(() => {
    const isFound = finder(query);
    return lives.filter(life => isFound([life.company.name, life.company.key]));
  }, [lives, query]);
  const counts = useMemo(() => Object.fromEntries(stages.map(each => [each, found.filter(life => life.stage === each).length])) as Record<Stage, number>, [found]);
  const shown = useMemo(() => {
    const chosen = stage ? found.filter(life => life.stage === stage) : found;
    const direction = sorting.direction === 'ascending' ? 1 : -1;
    return [...chosen].sort((a, b) => direction * compare[sorting.key](a, b) || compare.name(a, b));
  }, [found, stage, sorting.direction, sorting.key]);
  const pageItems = shown.slice(page * size, (page + 1) * size);
  const choose = (next: Stage | null) => { onStage(next); setPage(0); };

  return <div className="grid gap-4">
    <div className="flex flex-wrap items-center gap-2">
      <div aria-label="Etapa" className="flex flex-wrap gap-1.5" role="group">
        <Chip active={stage === null} onClick={() => choose(null)}>Todas <Count>{found.length}</Count></Chip>
        {stages.map(each => <Chip active={stage === each} key={each} onClick={() => choose(each)}>
          <span aria-hidden="true" className={cn('size-2 rounded-full', stageLooks[each].bar)} />{stageLooks[each].name} <Count>{counts[each]}</Count>
        </Chip>)}
      </div>
      <label className="relative ml-auto flex w-full items-center text-muted-foreground sm:w-64">
        <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
        <Input aria-label="Buscar empresa" className="pl-9" onChange={event => { setQuery(event.target.value); setPage(0); }} placeholder="Buscar empresa" type="search" value={query} />
      </label>
    </div>

    {shown.length === 0
      ? <EmptyState description={query.trim() ? 'Tente outro nome, ou outra etapa.' : 'Nenhuma empresa está nesta etapa agora.'} title="Nenhuma empresa aqui" />
      : <>
        <div className="ops-table"><Table aria-label="Empresas e suas etapas">
          <TableHeader>
            <TableRow>
              <SortHead column="name" sort={sort}>Empresa</SortHead>
              <SortHead column="stage" sort={sort}>Etapa</SortHead>
              <SortHead className="max-md:hidden" column="until" sort={sort}>Aberta até</SortHead>
              <SortHead className="text-right max-sm:hidden" column="renewals" sort={sort}>Renovações</SortHead>
              <TableHead className="w-12"><span className="sr-only">Ações</span></TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {pageItems.map(life => <TableRow key={life.company.id}>
              <TableCell>
                <button className="m-0 flex min-w-0 cursor-pointer items-center gap-3 rounded-md border-0 bg-transparent p-0 text-left focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
                  onClick={() => onOpen(life)} type="button">
                  <CompanyAvatar logo={life.company.logoReference} name={life.company.name} />
                  <span className="truncate font-semibold">{life.company.name}</span>
                </button>
              </TableCell>
              <TableCell><StageBadge stage={life.stage} /></TableCell>
              <TableCell className="whitespace-nowrap text-sm text-muted-foreground tabular-nums max-md:hidden">{termOf(life.company).replace(/^aberta até /, '')}</TableCell>
              <TableCell className="text-right max-sm:hidden">{(life.company.renewals ?? 0) > 0 ? <RenewalsMark count={life.company.renewals ?? 0} /> : <span className="text-sm text-muted-foreground">0</span>}</TableCell>
              <TableCell className="py-2 pr-2 text-right">
                {!life.company.isDemo && <Button aria-label={`Prazo de uso da ${life.company.name}`} onClick={() => onAccess(life)} size="sm" variant="ghost"><CalendarClock /> Prazo de uso</Button>}
              </TableCell>
            </TableRow>)}
          </TableBody>
        </Table></div>
        <Pagination label="Paginação das empresas" onPage={setPage} onSize={setSize} page={page} size={size} total={shown.length} />
      </>}
  </div>;
}

function Chip({ active, onClick, children }: { active: boolean; onClick: () => void; children: ReactNode }) {
  return <button aria-pressed={active} className={cn('m-0 inline-flex min-h-8 cursor-pointer items-center gap-1.5 rounded-full border px-3 py-1 text-[0.8125rem] font-medium transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
    active ? 'border-primary bg-accent text-accent-foreground' : 'border-border bg-card text-muted-foreground hover:text-foreground')} onClick={onClick} type="button">{children}</button>;
}

const Count = ({ children }: { children: number }) => <span className="tabular-nums text-xs opacity-80">{children}</span>;
