import { Search } from 'lucide-react';
import { Input, NativeSelect } from '@/components/ui/input';
import type { StatusFilter } from './companiesView';

/** The search and the status the list of companies is filtered by. */
export default function CompanyFilters({ search, onSearch, status, onStatus }: {
  search: string; onSearch: (search: string) => void; status: StatusFilter; onStatus: (status: StatusFilter) => void;
}) {
  return (
    <div className="flex flex-wrap items-center gap-2.5">
      <label className="relative flex min-w-0 flex-[1_1_16rem] items-center text-muted-foreground sm:max-w-sm">
        <Search className="pointer-events-none absolute left-3 size-4" />
        <Input aria-label="Buscar empresa" className="pl-9" placeholder="Buscar por nome ou identificador" type="search" value={search}
          onChange={(event) => onSearch(event.target.value)} />
      </label>
      <NativeSelect aria-label="Status" className="w-auto max-sm:w-full max-sm:basis-full" value={status}
        onChange={(event) => onStatus(event.target.value as StatusFilter)}>
        <option value="all">Todos os status</option>
        <option value="active">Ativas</option>
        <option value="demo">De demonstração</option>
        <option value="inactive">Inativas</option>
        <option value="closed">Encerradas</option>
        <option value="soon">Vencem em 7 dias</option>
      </NativeSelect>
    </div>
  );
}
