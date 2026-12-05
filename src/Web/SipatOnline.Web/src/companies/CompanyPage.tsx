import { Award, KeyRound, MapPinned, MoreHorizontal, Search, ShieldCheck, Trash2, TriangleAlert, UserPlus } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Navigate, useLocation, useParams, useSearchParams } from 'react-router-dom';
import {
  changePlatformCompanyEmployeesStatus,
  getPlatformCompanyEmployees,
  getPlatformDashboard,
  type PlatformCompanyEmployee,
  type PlatformCompanyEmployeePage,
  type PlatformCompanyOverview,
} from '@/api';
import CompanyCertificateLogoPanel from '@/CompanyCertificateLogoPanel';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { Input } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import LoadingState from '@/LoadingState';
import ParticipantOutcomesPanel from '@/ParticipantOutcomesPanel';
import { DeleteAccountsDialog, PromoteDialog, ResetPasswordsDialog, type AccountTarget } from '@/collaborators/AccountDialogs';
import AddCollaboratorsDialog from '@/collaborators/AddCollaboratorsDialog';
import { LevelBadge } from '@/collaborators/levels';
import UnplacedNotice from '@/collaborators/UnplacedNotice';
import AdministrationPanel from '@/coordination/AdministrationPanel';
import DelegateDialog, { type DelegatePerson } from '@/coordination/DelegateDialog';
import { unplacedName, useUnitScope } from '@/trainings/unitScope';
import AddAdministratorDialog from './AddAdministratorDialog';
import CompanyAddress from './CompanyAddress';
import CompanyAvatar from './CompanyAvatar';
import PeopleLimitButton from './PeopleLimitButton';

const pageSize = 50;
const searchDelay = 300;

/** Active is the normal case and stays quiet; only an inactive person stands out. */
function ActiveStatus({ isActive }: { isActive: boolean }) {
  return isActive
    ? <span className="inline-flex items-center gap-1.5 text-sm text-muted-foreground"><span aria-hidden="true" className="size-1.5 rounded-full bg-success" />Ativo</span>
    : <Badge variant="warning">Inativo</Badge>;
}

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
  const [page, setPage] = useState<PlatformCompanyEmployeePage | null>(null);
  const [overview, setOverview] = useState<PlatformCompanyOverview | null>(null);
  const [searchInput, setSearchInput] = useState(initialSearch);
  const [search, setSearch] = useState(initialSearch);
  const [includeInactive, setIncludeInactive] = useState(false);
  const [offset, setOffset] = useState(0);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');
  const [summaryError, setSummaryError] = useState('');
  const [notice, setNotice] = useState('');
  const [addingAdmin, setAddingAdmin] = useState(false);
  const [importing, setImporting] = useState(false);
  const [accountAction, setAccountAction] = useState<{ kind: 'promote' | 'delete' | 'password'; people: AccountTarget[] } | null>(null);
  const [delegating, setDelegating] = useState<DelegatePerson[] | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [reload, setReload] = useState(0);
  const [selected, setSelected] = useState<Set<string>>(new Set());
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

  // the list filters as the operator types, like the list of companies
  useEffect(() => {
    const term = searchInput.trim();
    if (term === search) return;
    const timer = window.setTimeout(() => { setOffset(0); setSearch(term); }, searchDelay);
    return () => window.clearTimeout(timer);
  }, [searchInput, search]);

  // another unit chosen in the sidebar is another list, from its first page
  useEffect(() => { setOffset(0); setSelected(new Set()); }, [place]);

  useEffect(() => {
    let current = true;
    setIsLoading(true);
    setError('');
    getPlatformCompanyEmployees(companyId, { offset, limit: pageSize, search, includeInactive, place })
      .then((result) => { if (current) setPage(result); })
      .catch((loadError) => {
        if (!current) return;
        setPage(null);
        setError(loadError instanceof Error ? loadError.message : 'Não foi possível carregar os colaboradores.');
      })
      .finally(() => { if (current) setIsLoading(false); });
    return () => { current = false; };
  }, [companyId, includeInactive, offset, search, reload, place]);

  const pageIds = page?.items.map((employee) => employee.id) ?? [];
  const allSelected = pageIds.length > 0 && pageIds.every((id) => selected.has(id));

  function toggleOne(id: string) {
    setSelected((current) => {
      const next = new Set(current);
      if (!next.delete(id)) next.add(id);
      return next;
    });
  }

  /** Everyone the list has with this search, the other pages too. */
  async function selectEveryone() {
    setIsChangingStatus(true);
    setError('');
    try {
      const all = new Set(selected);
      for (let next = 0, total = 1; next < total; next += pageSize) {
        const part = await getPlatformCompanyEmployees(companyId, { offset: next, limit: pageSize, search, includeInactive, place });
        part.items.forEach((employee) => all.add(employee.id));
        total = part.totalCount;
      }
      setSelected(all);
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Não foi possível selecionar todos.');
    } finally {
      setIsChangingStatus(false);
    }
  }

  /** Whether the selection has someone active (true) or inactive (false); people chosen on another page count as both. */
  function selectionHas(isActive: boolean) {
    const chosen = page?.items.filter((employee) => selected.has(employee.id)) ?? [];
    return chosen.length < selected.size || chosen.some((employee) => employee.isActive === isActive);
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
      setReload((value) => value + 1);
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
    setReload((value) => value + 1);
    setRefreshKey((value) => value + 1);
  }

  /** The people selected; someone chosen on another page comes without the name. */
  const chosen = (): AccountTarget[] => [...selected].map((id) => page?.items.find((employee) => employee.id === id) ?? { id });
  const onPage = page?.items.filter((employee) => selected.has(employee.id)) ?? [];
  /** Who can be given a unit: with access, and not of the administration, who already reaches all of them. */
  const delegable = (employee: PlatformCompanyEmployee) => employee.isActive && employee.level !== 'Administrator';
  const about = (employee: PlatformCompanyEmployee): DelegatePerson => ({ id: employee.id, name: employee.displayName, unitId: employee.unitId ?? null });

  // the addresses from before the operation's pages were called as the portal's
  if (section === 'administradores' || section === 'participantes')
    return <Navigate replace to={`/platform/companies/${companyId}/${section === 'administradores' ? 'administracao' : 'colaboradores'}${location.search}`} />;

  const companyName = page?.companyName ?? overview?.name ?? '';
  const currentPage = Math.floor(offset / pageSize) + 1;
  const pageCount = Math.max(1, Math.ceil((page?.totalCount ?? 0) / pageSize));
  const canSetCertificateLogo = overview?.plan === undefined || overview.plan === 'Ouro' || overview.plan === 'Diamante';
  const missingAdministrator = overview !== null && overview.administratorCount === 0;
  const participantCount = page?.totalCount ?? overview?.employeeCount ?? 0;
  // whose number it is, when it is not the whole company's
  const placeName = unplaced ? unplacedName : unit?.name;

  return (
    <div className="page-content">
      <Page>
        <div className="flex flex-wrap items-center gap-4">
          {companyName && <CompanyAvatar className="size-12 text-base" logo={overview?.logoReference} name={companyName} />}
          <PageHeader
            actions={(
              <>
                {canSetCertificateLogo && <DropdownMenu modal={false}>
                  <DropdownMenuTrigger asChild><Button variant="outline"><MoreHorizontal /> Mais</Button></DropdownMenuTrigger>
                  <DropdownMenuContent>
                    <DropdownMenuItem onSelect={() => setCertificateLogoRequest((value) => value + 1)}><Award /> Logo do certificado</DropdownMenuItem>
                  </DropdownMenuContent>
                </DropdownMenu>}
              </>
            )}
            badge={overview && (overview.isActive
              ? <span className="inline-flex items-center gap-1.5 text-sm text-muted-foreground"><span aria-hidden="true" className="size-1.5 rounded-full bg-success" />Ativa</span>
              : <Badge variant="warning">Inativa</Badge>)}
            className="flex-1 items-center"
            description={page ? <CompanyAddress className="text-sm" companyKey={page.companyKey} /> : 'Carregando dados da empresa...'}
            title={companyName || (isLoading ? 'Carregando empresa...' : 'Empresa')}
          />
        </div>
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

            {selected.size > 0 && <div aria-label="Ações para os selecionados" className="flex flex-wrap items-center gap-2 rounded-lg bg-accent px-3 py-2" role="group">
              <strong className="text-sm">{selected.size} {selected.size === 1 ? 'selecionado' : 'selecionados'}</strong>
              {allSelected && page && selected.size < page.totalCount && <Button disabled={isChangingStatus} onClick={() => void selectEveryone()} size="sm" variant="outline">Selecionar todos os {page.totalCount.toLocaleString('pt-BR')}</Button>}
              {selectionHas(true) && <Button disabled={isChangingStatus} onClick={() => void changeStatus(false)} size="sm" variant="outline">Inativar</Button>}
              {selectionHas(false) && <Button disabled={isChangingStatus} onClick={() => void changeStatus(true)} size="sm" variant="outline">Reativar</Button>}
              {onPage.length === selected.size && onPage.some(delegable) && <Button disabled={isChangingStatus} onClick={() => setDelegating(onPage.filter(delegable).map(about))} size="sm" variant="outline">Delegar coordenação</Button>}
              {!selectionHas(false) && onPage.every((employee) => employee.level !== 'Administrator') && <Button disabled={isChangingStatus} onClick={() => setAccountAction({ kind: 'promote', people: chosen() })} size="sm" variant="outline">Tornar administrador</Button>}
              {selectionHas(true) && <Button disabled={isChangingStatus} onClick={() => setAccountAction({ kind: 'password', people: chosen() })} size="sm" variant="outline"><KeyRound /> Redefinir senha</Button>}
              {selectionHas(true) && <Button disabled={isChangingStatus} onClick={() => setAccountAction({ kind: 'delete', people: chosen() })} size="sm" variant="danger"><Trash2 /> Excluir {selected.size.toLocaleString('pt-BR')}</Button>}
              <Button disabled={isChangingStatus} onClick={() => setSelected(new Set())} size="sm" variant="ghost">Limpar seleção</Button>
            </div>}

            {isLoading ? (
              <LoadingState className="list-state">Carregando colaboradores...</LoadingState>
            ) : page && page.items.length > 0 ? (
              <>
                <Table aria-label="Colaboradores da empresa">
                  <TableHeader>
                    <TableRow>
                      <TableHead className="w-10" scope="col">
                        <input aria-label="Selecionar todos desta página" checked={allSelected} className="size-4 accent-[var(--brand-primary)]" type="checkbox"
                          onChange={() => setSelected(allSelected ? new Set() : new Set(pageIds))} />
                      </TableHead>
                      <TableHead scope="col">Nome</TableHead>
                      <TableHead className="max-lg:hidden" scope="col">Login</TableHead>
                      {units.length > 0 && <TableHead className="max-sm:hidden" scope="col">Unidade</TableHead>}
                      <TableHead className="max-sm:hidden" scope="col">Papel</TableHead>
                      <TableHead scope="col">Conclusão</TableHead>
                      <TableHead className="max-md:hidden" scope="col">Status</TableHead>
                      <TableHead className="w-64 max-sm:w-auto" scope="col"><span className="sr-only">Histórico</span></TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {page.items.map((employee) => (
                      <TableRow
                        className="cursor-pointer"
                        data-state={selected.has(employee.id) ? 'selected' : undefined}
                        key={employee.id}
                        // the whole row opens the history; checkboxes, buttons and the history dialog itself keep their own clicks
                        onClick={(event) => {
                          const target = event.target as HTMLElement;
                          if (!event.currentTarget.contains(target) || target.closest('input, button, a, label')) return;
                          event.currentTarget.querySelector<HTMLButtonElement>('.participant-outcomes-trigger')?.click();
                        }}
                      >
                        <TableCell>
                          <input aria-label={`Selecionar ${employee.displayName}`} checked={selected.has(employee.id)} className="size-4 accent-[var(--brand-primary)]" type="checkbox"
                            onChange={() => toggleOne(employee.id)} />
                        </TableCell>
                        <TableCell className="font-semibold">{employee.displayName}</TableCell>
                        <TableCell className="text-muted-foreground max-lg:hidden">{employee.loginIdentifier}</TableCell>
                        {units.length > 0 && <TableCell className="text-sm max-sm:hidden">
                          {employee.unitName ? <span className="grid"><span>{employee.unitName}</span>{employee.sectorName && <span className="text-xs text-muted-foreground">{employee.sectorName}</span>}</span>
                            : employee.isActive ? <Badge variant="warning">{unplacedName}</Badge> : '—'}
                        </TableCell>}
                        <TableCell className="text-sm text-muted-foreground max-sm:hidden">
                          {employee.level === 'Administrator' || employee.level === 'Coordinator' ? <LevelBadge level={employee.level} /> : 'Colaborador'}
                        </TableCell>
                        <TableCell>
                          <div
                            aria-label={`${employee.progressPercentage}% concluído; ${employee.completedLessonCount} de ${employee.lessonCount} aulas`}
                            aria-valuemax={100}
                            aria-valuemin={0}
                            aria-valuenow={employee.progressPercentage}
                            className="flex items-center gap-2"
                            role="progressbar"
                          >
                            <span aria-hidden="true" className="h-1.5 w-24 shrink-0 overflow-hidden rounded-full bg-muted">
                              <span className="block h-full rounded-full bg-primary" style={{ width: `${employee.progressPercentage}%` }} />
                            </span>
                            <strong className="text-sm tabular-nums">{employee.progressPercentage}%</strong>
                          </div>
                        </TableCell>
                        <TableCell className="max-md:hidden"><ActiveStatus isActive={employee.isActive} /></TableCell>
                        <TableCell className="py-2 pr-2 text-right">
                          <span className="inline-flex items-center gap-1">
                          <ParticipantOutcomesPanel companyId={companyId} participantId={employee.id} participantName={employee.displayName} quiet />
                          {employee.isActive && <>
                            <Button aria-label={`Excluir ${employee.displayName}`} onClick={() => setAccountAction({ kind: 'delete', people: [employee] })} size="sm" variant="danger"><Trash2 /> <span className="max-sm:sr-only">Excluir</span></Button>
                            {/* an administrator has no menu: an empty slot of the same width keeps Histórico and Excluir in line with the other rows */}
                            {employee.level === 'Administrator' && <span aria-hidden="true" className="invisible"><Button size="sm" tabIndex={-1} variant="ghost"><MoreHorizontal /></Button></span>}
                            {employee.level !== 'Administrator' && <DropdownMenu modal={false}>
                              <DropdownMenuTrigger asChild><Button aria-label={`Ações de ${employee.displayName}`} size="sm" variant="ghost"><MoreHorizontal /></Button></DropdownMenuTrigger>
                              <DropdownMenuContent>
                                <DropdownMenuItem onSelect={() => setDelegating([about(employee)])}><MapPinned /> {employee.level === 'Coordinator' ? 'Mudar coordenação' : 'Delegar coordenação'}</DropdownMenuItem>
                                <DropdownMenuItem onSelect={() => setAccountAction({ kind: 'promote', people: [employee] })}><ShieldCheck /> Tornar administrador</DropdownMenuItem>
                              </DropdownMenuContent>
                            </DropdownMenu>}
                          </>}
                          </span>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
                {pageCount > 1 && <div aria-label="Paginação de colaboradores" className="flex flex-wrap items-center justify-between gap-3 text-sm text-muted-foreground" role="group">
                  <span>Página {currentPage} de {pageCount} · {page.totalCount.toLocaleString('pt-BR')} resultados</span>
                  <div className="flex gap-2">
                    <Button disabled={offset === 0 || isLoading} onClick={() => setOffset(Math.max(0, offset - pageSize))} size="sm" variant="outline">Anterior</Button>
                    <Button disabled={offset + pageSize >= page.totalCount || isLoading} onClick={() => setOffset(offset + pageSize)} size="sm" variant="outline">Próxima</Button>
                  </div>
                </div>}
              </>
            ) : (
              <EmptyState title={search ? 'Nenhum colaborador encontrado. Tente outro nome ou login.' : 'Nenhum colaborador para exibir.'} />
            )}
          </section>
        ) : (
          <AdministrationPanel company={{ id: companyId, name: companyName }} onChanged={() => { setReload((value) => value + 1); setRefreshKey((value) => value + 1); }} />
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
            setReload((value) => value + 1);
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
