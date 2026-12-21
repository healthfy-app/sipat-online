import { FlaskConical, Plus, Search } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { dayLabel, daysUntil, warningDays } from '@/access/dates';
import { getPlatformDashboard, type PlatformCompanyOverview } from '@/api';
import { Button } from '@/components/ui/button';
import { Input, NativeSelect } from '@/components/ui/input';
import { EmptyState, Page } from '@/components/ui/page';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { useSort } from '@/components/ui/sort';
import '@/OpsIdentity.css';
import { pluralize } from '@/courseEditor/courseFormat';
import LoadingState from '@/LoadingState';
import { finder } from '@/lib/search';
import { CountUp } from '@/components/ui/count-up';
import AddAdministratorDialog from './AddAdministratorDialog';
import CompanyAccessDialog from './CompanyAccessDialog';
import CompanyContractDialog from './CompanyContractDialog';
import CompanyPlanDialog from './CompanyPlanDialog';
import CompanyStatusDialog from './CompanyStatusDialog';
import type { CompanySwitch } from './companySwitches';
import CompaniesTable, { type CompanyRowActions, type CompanySortKey } from './CompaniesTable';
import CreateCompanyDialog from './CreateCompanyDialog';
import PeopleLimitDialog, { limitText } from './PeopleLimitDialog';

type StatusFilter = 'all' | 'active' | 'inactive' | 'closed' | 'soon';
type SortKey = CompanySortKey;

/** A company that has a term: whether its last day is past, or comes within the week the panel already warns about. */
function matchesStatus(company: PlatformCompanyOverview, filter: StatusFilter): boolean {
  if (filter === 'all') return true;
  if (filter === 'active') return company.isActive;
  if (filter === 'inactive') return !company.isActive;
  if (!company.accessUntil) return false;
  const left = daysUntil(company.accessUntil);
  return filter === 'closed' ? left < 0 : left >= 0 && left <= warningDays;
}

export default function CompaniesPage() {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const [companies, setCompanies] = useState<PlatformCompanyOverview[]>([]);
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState<StatusFilter>('active');
  const order = useSort<SortKey>('name');
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  const sort = { ...order, by: (key: SortKey) => { order.by(key); setPage(0); } };
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [adminTarget, setAdminTarget] = useState<PlatformCompanyOverview | null>(null);
  const [contractTarget, setContractTarget] = useState<PlatformCompanyOverview | null>(null);
  const [planTarget, setPlanTarget] = useState<PlatformCompanyOverview | null>(null);
  const [limitTarget, setLimitTarget] = useState<PlatformCompanyOverview | null>(null);
  const [accessTarget, setAccessTarget] = useState<PlatformCompanyOverview | null>(null);
  const [statusTarget, setStatusTarget] = useState<PlatformCompanyOverview | null>(null);
  const isCreating = searchParams.get('nova-empresa') === '1';

  /** Turns something of the company off or back on, then reads the list again. */
  async function change(company: PlatformCompanyOverview, what: CompanySwitch) {
    setError(''); setNotice('');
    try {
      setNotice(await what.turn(company));
      await load();
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : what.failure);
    }
  }

  async function load() {
    setError('');
    try {
      setCompanies(await getPlatformDashboard());
    } catch (loadError) {
      setError(loadError instanceof Error ? loadError.message : 'Não foi possível carregar as empresas.');
    } finally {
      setIsLoading(false);
    }
  }

  useEffect(() => { void load(); }, []);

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

  // the numbers of the top speak of what is running: an inactive company and its people are out of them
  // a demonstration is no client: it has a count of its own
  const running = useMemo(() => companies.filter((company) => company.isActive && !company.isDemo), [companies]);
  const demos = companies.filter((company) => company.isActive && company.isDemo).length;
  const stopped = companies.filter((company) => !company.isActive).length;
  const participants = running.reduce((sum, company) => sum + company.employeeCount, 0);

  const sorted = useMemo(() => [...visible].sort((a, b) => {
    // whatever the order asked for, the inactive ones come after the ones that are running
    if (order.key !== 'status' && a.isActive !== b.isActive) return a.isActive ? -1 : 1;
    const comparison = order.key === 'participants' ? a.employeeCount - b.employeeCount
        : order.key === 'status' ? Number(a.isActive) - Number(b.isActive)
          : a.name.localeCompare(b.name, 'pt-BR');
    return order.direction === 'ascending' ? comparison : -comparison;
  }), [order.direction, order.key, visible]);

  const clients = sorted.filter((company) => !company.isDemo);
  const demoList = sorted.filter((company) => company.isDemo);
  const pageItems = clients.slice(page * size, (page + 1) * size);
  // the list opens on the companies that are running; the inactive ones are one choice away
  const hasFilters = search.trim() !== '' || statusFilter !== 'active';

  const rowActions: CompanyRowActions = {
    open: (company) => navigate(`/platform/companies/${company.id}`),
    contract: setContractTarget, admin: setAdminTarget, plan: setPlanTarget, limit: setLimitTarget, access: setAccessTarget, status: setStatusTarget, change,
  };

  return (
    <div className="page-content">
      <Page>
        <header className="ops-hero" data-slot="page-header">
          <div className="ops-hero-copy">
            <p className="ops-hero-eyebrow">Operação da plataforma</p>
            <h1 className="ops-hero-title">Empresas</h1>
            <p className="ops-hero-lead">{isLoading ? 'Carregando empresas...'
              : hasFilters ? `${visible.length} de ${companies.length} exibidas`
                : `${pluralize(running.length, 'empresa ativa', 'empresas ativas')} na plataforma`}</p>
            {!isLoading && <ul aria-label="Resumo das empresas" className="ops-hero-stats">
              <li><strong><CountUp value={running.length} /></strong> {running.length === 1 ? 'empresa ativa' : 'empresas ativas'}</li>
              <li><strong><CountUp value={participants} /></strong> {participants === 1 ? 'participante' : 'participantes'}</li>
              {demos > 0 && <li className="opacity-70"><strong><CountUp value={demos} /></strong> de demonstração</li>}
              {stopped > 0 && <li className="opacity-70"><strong><CountUp value={stopped} /></strong> {stopped === 1 ? 'inativa' : 'inativas'}</li>}
            </ul>}
          </div>
          <div className="ops-hero-actions">
            <Button className="ops-primary" onClick={() => setParam('nova-empresa', true)}><Plus /> Nova empresa</Button>
          </div>
        </header>

        {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
        {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}

        <div className="flex flex-wrap items-center gap-2.5">
          <label className="relative flex min-w-0 flex-[1_1_16rem] items-center text-muted-foreground sm:max-w-sm">
            <Search className="pointer-events-none absolute left-3 size-4" />
            <Input aria-label="Buscar empresa" className="pl-9" placeholder="Buscar por nome ou identificador" type="search" value={search}
              onChange={(event) => { setSearch(event.target.value); setPage(0); }} />
          </label>
          <NativeSelect aria-label="Status" className="w-auto max-sm:w-full max-sm:basis-full" value={statusFilter}
            onChange={(event) => { setStatusFilter(event.target.value as StatusFilter); setPage(0); }}>
            <option value="all">Todos os status</option>
            <option value="active">Ativas</option>
            <option value="inactive">Inativas</option>
            <option value="closed">Encerradas</option>
            <option value="soon">Vencem em 7 dias</option>
          </NativeSelect>
        </div>

        {isLoading ? (
          <LoadingState className="list-state">Carregando empresas...</LoadingState>
        ) : sorted.length === 0 ? (
          <EmptyState description="Tente outro nome ou identificador, ou limpe os filtros." title="Nenhuma empresa encontrada." />
        ) : (
          <>
            {clients.length > 0 && <CompaniesTable actions={rowActions} items={pageItems} label="Diretório de empresas" sort={sort} />}
            {clients.length > 0 && <Pagination label="Paginação de empresas" onPage={setPage} onSize={setSize} page={page} size={size} total={clients.length} />}
            {/* a demonstration is no client: it lives in its own list, under the real ones */}
            {demoList.length > 0 && (
              <section aria-labelledby="companies-demos" className="grid gap-3">
                <h2 className="m-0 flex items-center gap-2 text-base font-semibold" id="companies-demos">
                  <FlaskConical aria-hidden="true" className="size-4 text-muted-foreground" /> Empresas de demonstração
                  <span className="text-sm font-normal text-muted-foreground">{demoList.length}</span>
                </h2>
                <CompaniesTable actions={rowActions} items={demoList} label="Empresas de demonstração" sort={sort} />
              </section>
            )}
          </>
        )}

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

      {adminTarget && (
        <AddAdministratorDialog
          companyId={adminTarget.id}
          companyName={adminTarget.name}
          onClose={() => setAdminTarget(null)}
          onCreated={async (administrator) => {
            setAdminTarget(null);
            setNotice(`${administrator.displayName} agora administra a ${adminTarget.name}.`);
            await load();
          }}
        />
      )}

      {contractTarget && (
        <CompanyContractDialog
          company={contractTarget}
          onChanged={(plan, limit) => {
            setNotice(`${contractTarget.name}: plano ${plan}, ${limitText(limit)}.`);
            setContractTarget(null);
            void load();
          }}
          onClose={(changed) => {
            setContractTarget(null);
            if (changed) void load();
          }}
        />
      )}

      {planTarget && (
        <CompanyPlanDialog
          companyId={planTarget.id}
          companyName={planTarget.name}
          onChanged={(plan) => {
            setNotice(`${planTarget.name} agora está no plano ${plan}.`);
            setPlanTarget(null);
            void load();
          }}
          onClose={() => setPlanTarget(null)}
          plan={planTarget.plan ?? 'Diamante'}
        />
      )}

      {limitTarget && (
        <PeopleLimitDialog
          company={limitTarget}
          named
          onChanged={(limit) => {
            setNotice(`${limitTarget.name}: ${limitText(limit)}.`);
            setLimitTarget(null);
            void load();
          }}
          onClose={() => setLimitTarget(null)}
        />
      )}

      {accessTarget && (
        <CompanyAccessDialog
          accessUntil={accessTarget.accessUntil ?? null}
          companyId={accessTarget.id}
          companyName={accessTarget.name}
          isDemo={accessTarget.isDemo}
          onClose={() => setAccessTarget(null)}
          onSaved={(day) => {
            setNotice(day ? `${accessTarget.name}: aberta até ${dayLabel(day)}.` : `${accessTarget.name}: sem prazo.`);
            setAccessTarget(null);
            void load();
          }}
        />
      )}

      {statusTarget && (
        <CompanyStatusDialog
          company={statusTarget}
          onChanged={(message) => { setNotice(message); setStatusTarget(null); void load(); }}
          onClose={() => setStatusTarget(null)}
        />
      )}
    </div>
  );
}
