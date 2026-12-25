import { FlaskConical } from 'lucide-react';
import type { PlatformCompanyOverview } from '@/api';
import { EmptyState } from '@/components/ui/page';
import { Pagination } from '@/components/ui/pagination';
import type { Sort } from '@/components/ui/sort';
import LoadingState from '@/components/LoadingState';
import CompaniesTable, { type CompanyRowActions, type CompanySortKey } from './CompaniesTable';

type Props = {
  isLoading: boolean;
  /** The companies the filters leave, in order. */
  companies: PlatformCompanyOverview[];
  actions: CompanyRowActions;
  sort: Sort<CompanySortKey>;
  page: number;
  size: number;
  onPage: (page: number) => void;
  onSize: (size: number) => void;
};

/** The clients, a page at a time, and the demonstrations under them. */
export default function CompanyLists({ isLoading, companies, actions, sort, page, size, onPage, onSize }: Props) {
  if (isLoading) return <LoadingState>Carregando empresas...</LoadingState>;
  if (companies.length === 0) return <EmptyState description="Tente outro nome ou identificador, ou limpe os filtros." title="Nenhuma empresa encontrada." />;

  const clients = companies.filter((company) => !company.isDemo);
  const demoList = companies.filter((company) => company.isDemo);
  return (
    <>
      {clients.length > 0 && <CompaniesTable actions={actions} items={clients.slice(page * size, (page + 1) * size)} label="Diretório de empresas" sort={sort} />}
      {clients.length > 0 && <Pagination label="Paginação de empresas" onPage={onPage} onSize={onSize} page={page} size={size} total={clients.length} />}
      {/* a demonstration is no client: it lives in its own list, under the real ones */}
      {demoList.length > 0 && (
        <section aria-labelledby="companies-demos" className="grid gap-3">
          <h2 className="m-0 flex items-center gap-2 text-base font-semibold" id="companies-demos">
            <FlaskConical aria-hidden="true" className="size-4 text-muted-foreground" /> Empresas de demonstração
            <span className="text-sm font-normal text-muted-foreground">{demoList.length}</span>
          </h2>
          <CompaniesTable actions={actions} items={demoList} label="Empresas de demonstração" sort={sort} />
        </section>
      )}
    </>
  );
}
