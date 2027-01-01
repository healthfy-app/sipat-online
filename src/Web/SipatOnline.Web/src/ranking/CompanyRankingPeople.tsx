import { Search } from 'lucide-react';
import type { CompanyRanking, RankingPeopleColumn } from '@/api';
import { Input } from '@/components/ui/input';
import { EmptyState } from '@/components/ui/page';
import { Pagination } from '@/components/ui/pagination';
import type { Sort } from '@/components/ui/sort';
import { DrillNumber } from '@/drill/DrillNumber';
import { plural } from '@/lib/format';
import RankingPeopleTable from './RankingPeopleTable';

/** The people of the company's ranking: the search, the page of the table and the way through the pages. */
export function CompanyRankingPeople({ data, query, onQuery, loading, page, size, sort, onPage, onSize, onPerson, onPointless }: {
  data: CompanyRanking;
  query: string;
  onQuery: (query: string) => void;
  loading: boolean;
  page: number;
  size: number;
  sort: Sort<RankingPeopleColumn>;
  onPage: (page: number) => void;
  onSize: (size: number) => void;
  onPerson: (id: string) => void;
  /** Opens who has no point yet, and so is not on the list. */
  onPointless: () => void;
}) {
  const pointless = Math.max(0, data.participants - data.ranked);
  return <>
    <label className="relative flex min-w-0 items-center text-muted-foreground sm:max-w-md">
      <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
      <Input aria-label="Buscar colaborador" className="pl-9" onChange={event => onQuery(event.target.value)} placeholder="Buscar colaborador por nome" type="search" value={query} />
    </label>
    {data.ranked === 0
      ? <EmptyState description='Assim que alguém concluir um jogo marcado com "Vale para o ranking", a classificação aparece aqui.' title="Ninguém pontuou ainda" />
      : data.people.length === 0
        ? <EmptyState title="Ninguém com esse nome no ranking." />
        : <RankingPeopleTable loading={loading} onPerson={onPerson} people={data.people} sort={sort} />}
    {data.found > 0 && <Pagination busy={loading} label="Paginação do ranking" onPage={onPage} onSize={onSize} page={page} size={size} total={data.found}
      note={<DrillNumber onOpen={onPointless} value={pointless}>{plural(pointless, 'colaborador ainda sem pontos', 'colaboradores ainda sem pontos')}</DrillNumber>} />}
  </>;
}
