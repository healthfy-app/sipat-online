import { useMemo, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { Page, PageContent } from '@/components/ui/page';
import { usePageSize } from '@/components/ui/pagination';
import { useSort } from '@/components/ui/sort';
import { companyPeopleViews } from '@/companies/people/companyPeopleViews';
import { groupStep } from '@/companies/people/peopleSteps';
import { DrillPanel } from '@/drill/DrillPanel';
import { useDrill } from '@/drill/useDrill';
import { finder } from '@/lib/search';
import CompaniesHero from './CompaniesHero';
import type { CompanyRowActions, CompanySortKey } from './CompaniesTable';
import { isRunning, matchesStatus, sortCompanies, type StatusFilter } from './companiesView';
import CompanyFilters from './CompanyFilters';
import CompanyLists from './CompanyLists';
import CompanyRowDialog, { type CompanyWindow } from './CompanyRowDialog';
import CreateCompanyDialog from './CreateCompanyDialog';
import { useCompanyList } from './useCompanyList';

export default function CompaniesPage() {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState<StatusFilter>('active');
  const order = useSort<CompanySortKey>('name');
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  const sort = { ...order, by: (key: CompanySortKey) => { order.by(key); setPage(0); } };
  const { companies, isLoading, error, notice, setNotice, change, load } = useCompanyList();
  const [open, setOpen] = useState<CompanyWindow | null>(null);
  const drill = useDrill();
  const isCreating = searchParams.get('nova-empresa') === '1';

  function setParam(name: string, enabled: boolean) {
    setSearchParams((current) => {
      const next = new URLSearchParams(current);
      if (enabled) next.set(name, '1');
      else next.delete(name);
      return next;
    });
  }

  const found = useMemo(() => finder(search), [search]);
  const visible = useMemo(() => companies.filter((company) =>
    found([company.name, company.key])
    && matchesStatus(company, statusFilter)), [companies, statusFilter, found]);
  const sorted = useMemo(() => sortCompanies(visible, { key: order.key, direction: order.direction }), [order.direction, order.key, visible]);
  // the list opens on the companies that are running; the inactive ones are one choice away
  const hasFilters = search.trim() !== '' || statusFilter !== 'active';
  const filter = (status: StatusFilter, words = search) => { setStatusFilter(status); setSearch(words); setPage(0); };

  const show = (what: CompanyWindow['what']): CompanyRowActions[CompanyWindow['what']] => (company) => setOpen({ what, company });
  const rowActions: CompanyRowActions = {
    open: (company) => navigate(`/platform/companies/${company.id}`),
    contract: show('contract'), admin: show('admin'), plan: show('plan'), limit: show('limit'), access: show('access'), status: show('status'), change,
  };

  return (
    <PageContent>
      <Page>
        <CompaniesHero companies={companies} isLoading={isLoading} onCreate={() => setParam('nova-empresa', true)} onPeople={() => drill.open(groupStep())}
          onShow={status => filter(status, '')} shown={hasFilters ? visible.length : null} />

        <DoneNote>{notice}</DoneNote>
        <ErrorNote>{error}</ErrorNote>

        <CompanyFilters search={search} status={statusFilter}
          onSearch={(words) => filter(statusFilter, words)}
          onStatus={filter} />

        <CompanyLists actions={rowActions} companies={sorted} isLoading={isLoading} onPage={setPage} onSize={setSize} page={page} size={size} sort={sort} />
      </Page>

      {isCreating && (
        <CreateCompanyDialog
          onClose={() => setParam('nova-empresa', false)}
          onCreated={async (company) => {
            setParam('nova-empresa', false);
            setNotice(`${company.name} foi cadastrada e o administrador inicial foi criado.`);
            await load();
          }}
        />
      )}

      <CompanyRowDialog onClose={() => setOpen(null)} onNotice={setNotice} open={open} reload={load} />
      <DrillPanel drill={drill} views={companyPeopleViews(drill, companies, () => ({
        title: 'Participantes', description: 'Com acesso ativo, nas empresas ativas', companies: companies.filter(isRunning),
      }))} />
    </PageContent>
  );
}
