import { Search, TriangleAlert, UserPlus } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Navigate, useLocation, useParams, useSearchParams } from 'react-router-dom';
import { changePlatformCompanyEmployeesStatus, getPlatformDashboard, type PlatformCompanyOverview } from '@/api';
import CompanyCertificateLogoPanel from '@/CompanyCertificateLogoPanel';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { EmptyState, Page } from '@/components/ui/page';
import { Pagination } from '@/components/ui/pagination';
import LoadingState from '@/LoadingState';
import { DeleteAccountsDialog, PromoteDialog, ResetPasswordsDialog, type AccountTarget } from '@/collaborators/AccountDialogs';
import AddCollaboratorsDialog from '@/collaborators/AddCollaboratorsDialog';
import UnplacedNotice from '@/collaborators/UnplacedNotice';
import AdministrationPanel from '@/coordination/AdministrationPanel';
import DelegateDialog, { type DelegatePerson } from '@/coordination/DelegateDialog';
import { unplacedName, useUnitScope } from '@/trainings/unitScope';
import { planHas } from '@/plans/offers';
import AddAdministratorDialog from './AddAdministratorDialog';
import CompanyEmployeesTable from './CompanyEmployeesTable';
import CompanyHeader from './CompanyHeader';
import CompanySelectionBar from './CompanySelectionBar';
import PeopleLimitButton from './PeopleLimitButton';
import { useCompanyEmployees } from './useCompanyEmployees';

/**
 * One company, seen by the operator. The sidebar (CompanyNav) is the navigation of every company page and already
 * names the company and its plan; this page shows the company once, its main actions, and the section the sidebar
 * chose: its collaborators (default), of the unit chosen in the sidebar, or its administration.
 */
export default function CompanyPage() {
  const { companyId = '', section } = useParams<{ companyId: string; section?: string }>();
  const initialSearch = useSearchParams()[0].get('busca')?.trim() ?? '';
  const location = useLocation();
  const showingAdministration = section === 'administracao';
  const { unit, unplaced, place, units } = useUnitScope();
  const list = useCompanyEmployees(companyId, place, initialSearch);
  const { page, size, setSize, searchInput, setSearchInput, search, includeInactive, setIncludeInactive, offset, setOffset, isLoading, error, setError, selected, setSelected } = list;
  const [overview, setOverview] = useState<PlatformCompanyOverview | null>(null);
  const [summaryError, setSummaryError] = useState('');
  const [notice, setNotice] = useState('');
  const [addingAdmin, setAddingAdmin] = useState(false);
  const [importing, setImporting] = useState(false);
  const [accountAction, setAccountAction] = useState<{ kind: 'promote' | 'delete' | 'password'; people: AccountTarget[] } | null>(null);
  const [delegating, setDelegating] = useState<DelegatePerson[] | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [isChangingStatus, setIsChangingStatus] = useState(false);
  const [certificateLogoRequest, setCertificateLogoRequest] = useState(0);

  useEffect(() => {
    let current = true;
    setSummaryError('');
    getPlatformDashboard()
      .then((companies) => { if (current) setOverview(companies.find((company) => company.id === companyId) ?? null); })
      .catch((loadError) => {
        if (!current) return;
        setOverview(null);
        setSummaryError(loadError instanceof Error ? loadError.message : 'Não foi possível carregar os dados da empresa.');
      });
    return () => { current = false; };
  }, [companyId, refreshKey]);

  /** Everyone the list has with this search, the other pages too. */
  async function selectEveryone() {
    setIsChangingStatus(true);
    setError('');
    try {
      setSelected(await list.everyone());
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Não foi possível selecionar todos.');
    } finally {
      setIsChangingStatus(false);
    }
  }

  async function changeStatus(isActive: boolean) {
    const ids = [...selected];
    if (ids.length === 0) return;
    const verb = isActive ? 'reativar' : 'inativar';
    const target = ids.length === 1 ? 'o colaborador escolhido' : `os ${ids.length} colaboradores escolhidos`;
    if (!window.confirm(`Deseja ${verb} ${target}? ${isActive ? 'Eles voltam a acessar a plataforma.' : 'Eles deixam de acessar a plataforma, mas o histórico é mantido.'}`)) return;
    setIsChangingStatus(true);
    setError('');
    try {
      const result = await changePlatformCompanyEmployeesStatus(companyId, ids, isActive);
      setNotice(result.changed === 0
        ? 'Nada mudou: os colaboradores escolhidos já estavam nesse estado.'
        : `${result.changed} ${result.changed === 1 ? 'colaborador' : 'colaboradores'} ${isActive ? 'reativado' : 'inativado'}${result.changed === 1 ? '' : 's'}.`);
      setSelected(new Set());
      list.reload();
      setRefreshKey((value) => value + 1);
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Não foi possível alterar os colaboradores.');
    } finally {
      setIsChangingStatus(false);
    }
  }

  function accountsChanged(message: string) {
    setAccountAction(null);
    setSelected(new Set());
    setError('');
    setNotice(message);
    setOffset(0);
    list.reload();
    setRefreshKey((value) => value + 1);
  }

  /** The people selected; someone chosen on another page comes without the name. */
  const chosen = (): AccountTarget[] => [...selected].map((id) => page?.items.find((employee) => employee.id === id) ?? { id });

  // the addresses from before the operation's pages were called as the portal's
  if (section === 'administradores' || section === 'participantes')
    return <Navigate replace to={`/platform/companies/${companyId}/${section === 'administradores' ? 'administracao' : 'colaboradores'}${location.search}`} />;

  const companyName = page?.companyName ?? overview?.name ?? '';
  const canSetCertificateLogo = !overview || planHas(overview.plan, 'certificate');
  const missingAdministrator = overview !== null && overview.administratorCount === 0;
  const participantCount = page?.totalCount ?? overview?.employeeCount ?? 0;
  // whose number it is, when it is not the whole company's
  const placeName = unplaced ? unplacedName : unit?.name;

  return (
    <div className="page-content">
      <Page>
        <CompanyHeader
          companyKey={page?.companyKey}
          companyName={companyName}
          loading={isLoading}
          onCertificateLogo={canSetCertificateLogo ? () => setCertificateLogoRequest((value) => value + 1) : undefined}
          overview={overview}
        />
        {canSetCertificateLogo && <CompanyCertificateLogoPanel companyId={companyId} openRequest={certificateLogoRequest} />}

        {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
        {summaryError && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{summaryError}</p>}

        {/* without an administrator nobody in the company can run its SIPAT: the most urgent thing on the page */}
        {missingAdministrator && !showingAdministration && (
          <div className="flex flex-wrap items-center gap-3 rounded-lg border border-warning/40 bg-warning-soft px-4 py-3 text-warning" role="status">
            <TriangleAlert aria-hidden="true" className="size-5 shrink-0" />
            <p className="m-0 min-w-0 flex-1 text-sm font-medium">Esta empresa ainda não tem administrador. Sem ele, ninguém da empresa consegue cuidar dos treinamentos.</p>
            <Button onClick={() => setAddingAdmin(true)} size="sm"><UserPlus /> Adicionar administrador</Button>
          </div>
        )}

        {!showingAdministration ? (
          <section aria-labelledby="company-participants-title" className="grid gap-4">
            <UnplacedNotice onPlaced={(message) => accountsChanged(message)} />
            <div className="flex flex-wrap items-center justify-between gap-3">
              <h2 className="m-0 text-lg font-semibold tracking-tight" id="company-participants-title">
                Colaboradores <span className="font-normal text-muted-foreground tabular-nums">· {placeName ? `${placeName} · ` : ''}{participantCount.toLocaleString('pt-BR')}</span>
              </h2>
              <div className="flex flex-wrap items-center gap-2">
                {overview && <PeopleLimitButton company={overview} onChanged={() => setRefreshKey((value) => value + 1)} />}
                <Button onClick={() => setImporting(true)} size="sm" variant="outline"><UserPlus /> Adicionar colaboradores</Button>
              </div>
            </div>
            {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
            <div aria-label="Filtros de colaboradores" className="flex flex-wrap items-center justify-between gap-3" role="group">
              <label className="relative flex min-w-0 flex-[1_1_20rem] items-center text-muted-foreground sm:max-w-sm">
                <Search className="pointer-events-none absolute left-3 size-4" />
                <Input aria-label="Buscar por nome ou login" className="pl-9" placeholder="Buscar por nome ou login" type="search"
                  value={searchInput} onChange={(event) => setSearchInput(event.target.value)} />
              </label>
              <label className="m-0 flex cursor-pointer items-center gap-2 text-sm text-muted-foreground">
                <input checked={includeInactive} className="size-4 accent-[var(--brand-primary)]" type="checkbox"
                  onChange={(event) => { setOffset(0); setIncludeInactive(event.target.checked); }} />
                Incluir inativos
              </label>
            </div>
            {selected.size > 0 && <CompanySelectionBar
              busy={isChangingStatus}
              employees={page?.items}
              onAccounts={(kind) => setAccountAction({ kind, people: chosen() })}
              onClear={() => setSelected(new Set())}
              onDelegate={setDelegating}
              onEveryone={() => void selectEveryone()}
              onStatus={(isActive) => void changeStatus(isActive)}
              selected={selected}
              total={page?.totalCount ?? 0}
            />}

            {isLoading ? (
              <LoadingState className="list-state">Carregando colaboradores...</LoadingState>
            ) : page && page.items.length > 0 ? (
              <>
                <CompanyEmployeesTable
                  companyId={companyId}
                  employees={page.items}
                  hasUnits={units.length > 0}
                  onDelegate={setDelegating}
                  onDelete={(employee) => setAccountAction({ kind: 'delete', people: [employee] })}
                  onPromote={(employee) => setAccountAction({ kind: 'promote', people: [employee] })}
                  onSelected={setSelected}
                  selected={selected}
                />
                <Pagination busy={isLoading} label="Paginação de colaboradores" onPage={(next) => setOffset(next * size)} onSize={setSize} page={Math.floor(offset / size)} size={size} total={page.totalCount} />
              </>
            ) : (
              <EmptyState title={search ? 'Nenhum colaborador encontrado. Tente outro nome ou login.' : 'Nenhum colaborador para exibir.'} />
            )}
          </section>
        ) : (
          <AdministrationPanel company={{ id: companyId, name: companyName }} onChanged={() => { list.reload(); setRefreshKey((value) => value + 1); }} />
        )}
      </Page>

      {importing && (
        <AddCollaboratorsDialog
          companyId={companyId}
          onClose={() => setImporting(false)}
          onCreated={async (message) => {
            setImporting(false);
            setNotice(message);
            setOffset(0);
            list.reload();
            setRefreshKey((value) => value + 1);
          }}
        />
      )}
      {accountAction?.kind === 'promote' && <PromoteDialog onClose={() => setAccountAction(null)} onDone={accountsChanged} people={accountAction.people} />}
      {delegating && <DelegateDialog onClose={() => setDelegating(null)} onDone={(message) => { setDelegating(null); accountsChanged(message); }} people={delegating} />}
      {accountAction?.kind === 'password' && <ResetPasswordsDialog companyId={companyId} onClose={() => setAccountAction(null)} onDone={accountsChanged} people={accountAction.people} />}
      {accountAction?.kind === 'delete' && <DeleteAccountsDialog onClose={() => setAccountAction(null)} onDone={accountsChanged} people={accountAction.people} />}
      {addingAdmin && (
        <AddAdministratorDialog
          companyId={companyId}
          companyName={companyName || 'empresa'}
          onClose={() => setAddingAdmin(false)}
          onCreated={async (administrator) => {
            setAddingAdmin(false);
            setNotice(`${administrator.displayName} agora administra a ${companyName}.`);
            setRefreshKey((value) => value + 1);
          }}
        />
      )}
    </div>
  );
}
