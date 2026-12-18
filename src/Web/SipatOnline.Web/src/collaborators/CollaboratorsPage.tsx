import { ChartNoAxesColumn, KeyRound, Lock, MapPinned, MoreHorizontal, Pencil, Search, ShieldCheck, Trash2, UserPlus } from 'lucide-react';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { cn } from '@/lib/utils';
import { TrainingSelect } from '@/trainings/TrainingSelect';
import { unplacedName, useUnitScope } from '@/trainings/unitScope';
import { forWhom, useAudiences } from '@/trainings/useAudiences';
import { filterByTraining, useTrainingFilter } from '@/trainings/useTrainingFilter';
import {
  changeUserStatus, getCompanyRegistry, listAllParticipants, listLearningParticipation, listParticipantProfiles, NO_UNIT,
  type CompanyLevel, type CompanyRegistry, type LearningParticipantProgress, type MovedCoordinator, type ParticipantAccount, type ParticipantProfile,
} from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { Input, NativeSelect } from '@/components/ui/input';
import { EmptyState, Page, PageHeader, Stat } from '@/components/ui/page';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { getErrorMessage, pluralize } from '@/courseEditor/courseFormat';
import DelegateDialog from '@/coordination/DelegateDialog';
import MovedCoordinatorsDialog from '@/coordination/MovedCoordinatorsDialog';
import LoadingState from '@/LoadingState';
import { usePlan } from '@/plans/PlanContext';
import {
  filterParticipantProgress, receiving, summarizeParticipants, type ParticipantProgressFilter, type ParticipantProgressStatus, type ParticipantProgressSummary,
} from '@/participantProgress';
import { companyReportCsv, reportFileName } from '@/participantReports';
import { DeleteAccountsDialog, PromoteDialog, ResetPasswordsDialog } from './AccountDialogs';
import AddCollaboratorsDialog from './AddCollaboratorsDialog';
import { downloadCsv } from './csvFile';
import EditCollaboratorDialog from './EditCollaboratorDialog';
import { LevelBadge, may } from './levels';
import PlacementDialog from './PlacementDialog';
import { filterByPlacement, type PlacementFilter } from './profileFilter';
import ProgressDialog from './ProgressDialog';
import UnplacedNotice from './UnplacedNotice';

/** Who was taken out (inactive) is not in the list unless it is asked for. */
type ListFilter = ParticipantProgressFilter | 'active';
const filters: { value: ListFilter; label: string }[] = [
  { value: 'active', label: 'Com acesso' },
  { value: 'all', label: 'Todos, com inativos' },
  { value: 'in-progress', label: 'Em andamento' },
  { value: 'completed', label: 'Concluíram' },
  { value: 'not-started', label: 'Não iniciaram' },
  { value: 'no-tracks', label: 'Não recebem' },
  { value: 'inactive', label: 'Inativos' },
];

/** Everyone is a collaborator; the filter finds who, besides it, takes care of something. */
const levelFilters: { value: CompanyLevel | 'all'; label: string }[] = [
  { value: 'all', label: 'Todos os papéis' },
  { value: 'Administrator', label: 'Administradores' },
  { value: 'Coordinator', label: 'Coordenadores' },
  { value: 'Collaborator', label: 'Só colaboradores' },
];

const statusText: Record<ParticipantProgressStatus, string> = {
  completed: 'Concluiu', 'in-progress': 'Em andamento', 'not-started': 'Não iniciou', 'no-tracks': 'Não recebe', inactive: 'Inativo',
};

const missingFields = [
  { rule: 'requireRegistration', label: 'matrícula', missing: (profile?: ParticipantProfile) => !profile?.registrationNumber },
  { rule: 'requireEmail', label: 'e-mail', missing: (profile?: ParticipantProfile) => !profile?.email },
  { rule: 'requirePhone', label: 'telefone', missing: (profile?: ParticipantProfile) => !profile?.phone },
  { rule: 'requireUnit', label: 'unidade', missing: (profile?: ParticipantProfile) => !profile?.unitId, filter: 'unit' },
  { rule: 'requireSector', label: 'setor', missing: (profile?: ParticipantProfile) => !profile?.sectorId, filter: 'sector' },
] as const;

const initials = (name: string) => name.trim().split(/\s+/).slice(0, 2).map(word => word[0]?.toUpperCase() ?? '').join('') || '?';

/**
 * The collaborators of the company (a coordinator's: of their units) in one list: who they are, how far each one got in
 * the SIPAT, and what can be done about them — correct their data and password, give or take away access, delegate a
 * unit, download the report. Whoever administrates is one of them too; a button that would be refused is not shown.
 */
export default function CollaboratorsPage({ canAppoint = false, canDelegate = false }: { canAppoint?: boolean; canDelegate?: boolean }) {
  const [params] = useSearchParams();
  const [people, setPeople] = useState<ParticipantAccount[] | null>(null);
  const [rows, setRows] = useState<LearningParticipantProgress[]>([]);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [search, setSearch] = useState('');
  const [filter, setFilter] = useState<ListFilter>(() => filters.find(item => item.value === params.get('status'))?.value ?? 'active');
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [busy, setBusy] = useState(false);
  const [editing, setEditing] = useState<ParticipantAccount | null>(null);
  const [viewing, setViewing] = useState<ParticipantAccount | null>(null);
  const [adding, setAdding] = useState(false);
  // the SIPAT is over: the people are read, not changed (the one and the many, by hand or by sheet, come in the same dialog)
  const { readOnly, explain } = usePlan();
  const add = () => (readOnly ? explain('closed') : setAdding(true));
  const [profiles, setProfiles] = useState<Map<string, ParticipantProfile> | null>(null);
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  // the unit (or "sem unidade") comes from the switch at the top; its own filter is there only while that cannot be read
  const unitScope = useUnitScope();
  const { place } = unitScope;
  const [ownUnitFilter, setOwnUnitFilter] = useState<PlacementFilter>('all');
  const unitFilter: PlacementFilter = unitScope.active ? place ?? 'all' : ownUnitFilter;
  const setUnitFilter = (value: PlacementFilter) => {
    if (unitScope.active && value === NO_UNIT) unitScope.setPlace(NO_UNIT);
    else setOwnUnitFilter(value);
  };
  // the ones that do not receive the training chosen, shown only when asked for
  const [showOutside, setShowOutside] = useState(false);
  const audiences = useAudiences();
  const [sectorFilter, setSectorFilter] = useState<PlacementFilter>('all');
  const [placing, setPlacing] = useState(false);
  const [accountAction, setAccountActionNow] = useState<'promote' | 'delete' | 'delegate' | 'password' | null>(null);
  // closed: no account is deleted, promoted or has its password reset; the lock says why
  // one person's action from a row: refused before it leaves a selection behind
  const rowAccountAction = (person: ParticipantAccount, action: NonNullable<typeof accountAction>) => {
    if (readOnly) { explain('closed'); return; }
    setSelected(new Set([person.id])); setAccountAction(action);
  };
  const setAccountAction = (action: typeof accountAction) => (action && readOnly ? explain('closed') : setAccountActionNow(action));
  const [levelFilter, setLevelFilter] = useState<CompanyLevel | 'all'>('all');
  // who changed unit and coordinates another: asked about before the page goes on
  const [moved, setMoved] = useState<{ people: MovedCoordinator[]; message: string } | null>(null);

  const lastLoad = useRef(0);
  const load = useCallback(async () => {
    setError('');
    // unit, sector and the rules are extra: if they fail the list stays usable, just without those columns
    // with a unit chosen at the top, the server sends its people only
    // switching unit quickly: only the last answer asked for is shown
    const asked = ++lastLoad.current;
    const extras = Promise.allSettled([place ? listParticipantProfiles(place) : listParticipantProfiles(), getCompanyRegistry()]);
    try {
      const [accounts, participation] = await Promise.all([place ? listAllParticipants(place) : listAllParticipants(), place ? listLearningParticipation(place) : listLearningParticipation()]);
      if (asked !== lastLoad.current) return;
      setPeople(accounts); setRows(participation);
    } catch (failure) {
      setError(getErrorMessage(failure));
      setPeople(current => current ?? []);
    }
    const [profileResult, registryResult] = await extras;
    if (asked !== lastLoad.current) return;
    setProfiles(profileResult.status === 'fulfilled' ? new Map(profileResult.value.map(profile => [profile.id, profile])) : null);
    setRegistry(registryResult.status === 'fulfilled' ? registryResult.value : null);
    const failure = profileResult.status === 'rejected' ? profileResult.reason : registryResult.status === 'rejected' ? registryResult.reason : null;
    if (failure) setError(current => current || getErrorMessage(failure));
  }, [place]);
  useEffect(() => { void load(); }, [load]);

  // the list of people opens on all the trainings; one chosen shows who receives it
  const training = useTrainingFilter(rows, { startOnAll: true });
  const trainingRows = useMemo(() => filterByTraining(rows, training.selectedId), [training.selectedId, rows]);
  useEffect(() => { setShowOutside(false); }, [training.selectedId]);
  const showPlacement = !!profiles && !!registry;
  const placed = useMemo(
    () => (profiles ? new Set(filterByPlacement(people ?? [], profiles, unitFilter, sectorFilter).map(person => person.id)) : null),
    [people, profiles, unitFilter, sectorFilter],
  );
  // the people of the unit and the sector on screen
  const inScope = useMemo(
    () => (people ?? []).filter(person => (!placed || placed.has(person.id)) && (levelFilter === 'all' || (person.level ?? 'Collaborator') === levelFilter)),
    [people, placed, levelFilter],
  );
  const within = useMemo(() => receiving(inScope, trainingRows), [inScope, trainingRows]);
  // with a training chosen, who does not receive it stays out until asked for
  const listed = useMemo(() => {
    if (training.selectedId === null || showOutside || filter === 'no-tracks') return inScope;
    const outside = new Set(within.outside.map(person => person.id));
    return inScope.filter(person => !outside.has(person.id));
  }, [inScope, within, training.selectedId, showOutside, filter]);
  const summaries = useMemo(() => summarizeParticipants(listed, trainingRows), [listed, trainingRows]);
  const visible = useMemo(
    () => filterParticipantProgress(summaries, search, filter === 'active' ? 'all' : filter)
      .filter(item => filter !== 'active' || item.participant.isActive)
      .sort((a, b) => a.participant.displayName.localeCompare(b.participant.displayName, 'pt-BR')),
    [summaries, search, filter],
  );
  const groups = training.current ? audiences.get(training.current.id) : undefined;
  const audience = groups && registry && unitScope.units.length > 0 ? forWhom(groups, registry) : null;
  // only active people count: someone who can no longer enter does not need their registration completed
  const missing = useMemo(() => {
    if (!profiles || !registry) return [];
    const active = (people ?? []).filter(person => person.isActive);
    return missingFields
      .filter(item => registry.rules[item.rule])
      .map(item => ({ ...item, count: active.filter(person => item.missing(profiles.get(person.id))).length }))
      .filter(item => item.count > 0);
  }, [people, profiles, registry]);
  const nameOf = (items: { id: string; name: string }[] | undefined, id: string | null | undefined) => items?.find(item => item.id === id)?.name ?? '—';
  // the numbers on top follow the unit and the sector picked, so a unit or a sector is read at a glance; with a training
  // chosen they are only of who receives it
  const counts = useMemo(() => {
    const doing = summarizeParticipants(within.people, trainingRows);
    return {
      total: inScope.length,
      active: inScope.filter(person => person.isActive).length,
      receiving: within.people.length,
      completed: doing.filter(item => item.status === 'completed').length,
      running: doing.filter(item => item.status === 'in-progress').length,
    };
  }, [inScope, within, trainingRows]);
  // the spreadsheet is of the people on screen: who lost the access only goes when the list is showing them
  const reported = listed.filter(person => person.isActive || filter === 'all' || filter === 'inactive');
  const narrowed = search.trim() !== '' || filter !== 'active' || (!unitScope.active && ownUnitFilter !== 'all') || sectorFilter !== 'all' || levelFilter !== 'all';
  const clearFilters = () => { setSearch(''); setFilter('active'); setOwnUnitFilter('all'); setSectorFilter('all'); setLevelFilter('all'); };

  const ids = visible.map(item => item.participant.id);
  const chosen = (people ?? []).filter(person => selected.has(person.id));
  const allSelected = ids.length > 0 && ids.every(id => selected.has(id));
  const toggle = (id: string) => setSelected(current => { const next = new Set(current); if (!next.delete(id)) next.add(id); return next; });

  async function setStatus(active: boolean) {
    if (readOnly) { explain('closed'); return; }
    const targets = (people ?? []).filter(person => selected.has(person.id) && person.isActive !== active && may(person, 'Account'));
    if (targets.length === 0) { setNotice(active ? 'As pessoas escolhidas já estão ativas.' : 'As pessoas escolhidas já estão inativas.'); return; }
    const coordinating = active ? 0 : targets.filter(person => person.level === 'Coordinator').length;
    const also = coordinating > 0 ? ` ${pluralize(coordinating, 'pessoa deixa', 'pessoas deixam')} de coordenar a unidade.` : '';
    if (!active && !window.confirm(`Inativar ${pluralize(targets.length, 'colaborador', 'colaboradores')}? Eles deixam de entrar na plataforma, mas o histórico é mantido.${also}`)) return;
    setBusy(true); setError(''); setNotice('');
    const failed: string[] = [];
    for (const person of targets) {
      try { await changeUserStatus(person.id, active); } catch { failed.push(person.displayName); }
    }
    setBusy(false); setSelected(new Set());
    const done = targets.length - failed.length;
    setNotice(`${pluralize(done, 'colaborador', 'colaboradores')} ${active ? (done === 1 ? 'reativado' : 'reativados') : (done === 1 ? 'inativado' : 'inativados')}.`);
    if (failed.length > 0) setError(`Não foi possível alterar: ${failed.join(', ')}.`);
    await load();
  }


  const accountsChanged = (message: string) => { setAccountAction(null); setSelected(new Set()); setError(''); setNotice(message); void load(); };
  const refreshWith = async (message: string) => { setEditing(null); setAdding(false); if (message) setNotice(message); await load(); };
  const edited = async (message: string, person?: MovedCoordinator) => { await refreshWith(message); if (person && canDelegate) setMoved({ people: [person], message }); };
  /** Who can be given a unit: with access, and not of the administration, who already reaches all of them. */
  const delegable = (person: ParticipantAccount) => canDelegate && person.isActive && person.level !== 'Administrator';
  const about = (person: ParticipantAccount) => ({ id: person.id, name: person.displayName, unitId: profiles?.get(person.id)?.unitId ?? null });
  /** Of the ones chosen, who can lose the access, and whose record can be corrected: the others stay as they are. */
  const removable = chosen.filter(person => person.isActive && may(person, 'Account'));
  const placeable = chosen.filter(person => may(person, 'Record'));
  const hasLevels = !unitScope.mine && (people ?? []).some(person => person.level === 'Administrator' || person.level === 'Coordinator');

  return <Page>
    <PageHeader
      actions={<>
        <Button disabled={reported.length === 0} onClick={() => downloadCsv(reportFileName(training.selected?.title ?? 'empresa'), companyReportCsv(reported, trainingRows))} variant="outline">Baixar relatório (CSV)</Button>
        <Button onClick={add} variant={readOnly ? 'outline' : 'default'}>{readOnly ? <Lock /> : <UserPlus />} Adicionar colaboradores</Button>
      </>}
      description={unitScope.mine ? 'As pessoas da sua unidade e até onde cada uma chegou em cada treinamento.' : 'Todos os colaboradores da empresa e até onde cada um chegou em cada treinamento.'}
      eyebrow={unitScope.mine ? 'Gestão da unidade' : 'Gestão da empresa'}
      title="Colaboradores"
    />

    <TrainingSelect audience={audience} onChange={training.setSelectedId} trainings={training.trainings} value={training.selectedId} />
    {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
    {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}

    <UnplacedNotice onPlaced={refreshWith} />

    {people && <section aria-label="Resumo dos colaboradores" className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,11rem),1fr))] gap-3 max-[720px]:grid-cols-2">
      {training.selectedId !== null ? <Stat label="Recebem" value={counts.receiving} /> : <Stat label="Colaboradores" value={counts.total} />}
      <Stat hint={registry?.maxPeople ? `${(registry.people ?? (people ?? []).filter(person => person.isActive).length).toLocaleString('pt-BR')} de ${registry.maxPeople.toLocaleString('pt-BR')} acessos contratados em uso` : undefined}
        label="Com acesso ativo" value={counts.active} />
      <Stat label="Em andamento" value={counts.running} />
      <Stat label="Concluíram" value={counts.completed} />
    </section>}

    <section aria-label="Filtros" className="flex flex-wrap items-center gap-3">
      <label className="relative flex min-w-0 flex-[1_1_16rem] items-center text-muted-foreground sm:max-w-sm">
        <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
        <Input aria-label="Buscar por nome ou login" className="pl-9" onChange={event => setSearch(event.target.value)} placeholder="Buscar por nome ou login" type="search" value={search} />
      </label>
      <NativeSelect aria-label="Situação" className="w-auto min-w-44" onChange={event => setFilter(event.target.value as ListFilter)} value={filter}>
        {filters.map(item => <option key={item.value} value={item.value}>{item.label}</option>)}
      </NativeSelect>
      {hasLevels && <NativeSelect aria-label="Papel" className={cn('w-auto min-w-40', levelFilter !== 'all' && 'border-primary bg-accent font-semibold text-primary')} onChange={event => setLevelFilter(event.target.value as CompanyLevel | 'all')} value={levelFilter}>
        {levelFilters.map(item => <option key={item.value} value={item.value}>{item.label}</option>)}
      </NativeSelect>}
      {/* unit and sector are always there: a company that has none yet sees where they would be, and how to add them */}
      {showPlacement && !unitScope.active && <NativeSelect aria-label="Filtrar por unidade" className={cn('w-auto min-w-44', unitFilter !== 'all' && 'border-primary bg-accent font-semibold text-primary')} onChange={event => setUnitFilter(event.target.value)} value={unitFilter}>
        <option value="all">Todas as unidades</option>
        {registry.units.length === 0
          ? <option disabled value="empty">Nenhuma unidade cadastrada</option>
          : <>
            <option value={NO_UNIT}>{unplacedName}</option>
            {registry.units.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
          </>}
      </NativeSelect>}
      {showPlacement && <NativeSelect aria-label="Filtrar por setor" className={cn('w-auto min-w-44', sectorFilter !== 'all' && 'border-primary bg-accent font-semibold text-primary')} onChange={event => setSectorFilter(event.target.value)} value={sectorFilter}>
        <option value="all">Todos os setores</option>
        {registry.sectors.length === 0
          ? <option disabled value="empty">Nenhum setor cadastrado</option>
          : <>
            <option value="none">Sem setor</option>
            {registry.sectors.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
          </>}
      </NativeSelect>}
      {narrowed && <Button onClick={clearFilters} size="sm" variant="ghost">Limpar</Button>}
      {people && <span aria-live="polite" className="ml-auto text-sm tabular-nums text-muted-foreground max-sm:ml-0">
        {narrowed ? `${visible.length} de ${summaries.length}` : `${visible.length} ${visible.length === 1 ? 'colaborador' : 'colaboradores'}`}
      </span>}
      {training.selectedId !== null && within.outside.length > 0 && filter !== 'no-tracks' && <span className="inline-flex items-center gap-1 text-sm text-muted-foreground">
        {showOutside ? `Com ${within.outside.length.toLocaleString('pt-BR')} que não ${within.outside.length === 1 ? 'recebe' : 'recebem'}` : `mais ${within.outside.length.toLocaleString('pt-BR')} não ${within.outside.length === 1 ? 'recebe' : 'recebem'}`}
        <Button onClick={() => setShowOutside(!showOutside)} size="sm" variant="ghost">{showOutside ? 'Esconder' : 'Mostrar'}</Button>
      </span>}
    </section>
    {showPlacement && !unitScope.mine && registry.units.length === 0 && registry.sectors.length === 0 && <p className="-mt-1 m-0 text-[0.8125rem] text-muted-foreground">
      Para acompanhar por unidade e setor, <Link className="font-semibold text-primary underline-offset-2 hover:underline" to="/admin/cadastro">cadastre as unidades e os setores da empresa</Link>.
    </p>}
    {missing.length > 0 && <ul aria-label="Cadastros incompletos" className="m-0 grid list-none gap-1.5 p-0">
      {missing.map(item => <li className="flex flex-wrap items-center gap-2 rounded-md bg-muted px-3 py-2 text-sm" key={item.rule}>
        <span>{pluralize(item.count, 'pessoa', 'pessoas')} sem {item.label}</span>
        {'filter' in item && registry && (item.filter === 'unit' ? registry.units : registry.sectors).length > 0
          && <Button onClick={() => (item.filter === 'unit' ? setUnitFilter : setSectorFilter)(NO_UNIT)} size="sm" variant="outline">Mostrar quem está sem {item.label}</Button>}
      </li>)}
    </ul>}

    {selected.size > 0 && <div aria-label="Ações para os selecionados" className="flex flex-wrap items-center gap-2 rounded-lg bg-accent px-3 py-2" role="group">
      <strong className="text-sm">{selected.size} {selected.size === 1 ? 'selecionado' : 'selecionados'}</strong>
      {chosen.some(person => !person.isActive && may(person, 'Account')) && <Button disabled={busy} onClick={() => void setStatus(true)} size="sm" variant="outline">{readOnly && <Lock />} Reativar</Button>}
      {removable.length > 0 && <Button disabled={busy} onClick={() => void setStatus(false)} size="sm" variant="outline">{readOnly && <Lock />} Inativar</Button>}
      {/* always there: a company with no unit yet makes the first one right in the dialog */}
      {showPlacement && placeable.length > 0 && <Button disabled={busy} onClick={() => (readOnly ? explain('closed') : setPlacing(true))} size="sm" variant="outline">{readOnly && <Lock />} Unidade e setor</Button>}
      {chosen.some(delegable) && <Button disabled={busy} onClick={() => setAccountAction('delegate')} size="sm" variant="outline">{readOnly && <Lock />} Delegar coordenação</Button>}
      {canAppoint && chosen.length > 0 && chosen.every(person => person.isActive && person.level !== 'Administrator') && <Button disabled={busy} onClick={() => setAccountAction('promote')} size="sm" variant="outline">{readOnly && <Lock />} Tornar administrador</Button>}
      {removable.length > 0 && <Button disabled={busy} onClick={() => setAccountAction('password')} size="sm" variant="outline">{readOnly ? <Lock /> : <KeyRound />} Redefinir senha</Button>}
      {removable.length > 0 && <Button disabled={busy} onClick={() => setAccountAction('delete')} size="sm" variant="danger">{readOnly ? <Lock /> : <Trash2 />} Excluir {removable.length.toLocaleString('pt-BR')}</Button>}
      <Button disabled={busy} onClick={() => setSelected(new Set())} size="sm" variant="ghost">Limpar seleção</Button>
    </div>}

    {!people && <LoadingState>Carregando os colaboradores...</LoadingState>}
    {people && people.length === 0 && !error && <EmptyState action={<Button onClick={add} variant={readOnly ? 'outline' : 'default'}>{readOnly && <Lock />} Adicionar colaboradores</Button>} description="Adicione um a um ou importe uma planilha." title="Nenhum colaborador ainda." />}
    {people && people.length > 0 && visible.length === 0 && <EmptyState description="Tente outro nome ou login, ou mude o filtro." title="Nenhum colaborador encontrado." />}
    {visible.length > 0 && <>
      <Table aria-label="Colaboradores da empresa">
        <TableHeader>
          <TableRow>
            <TableHead className="w-10" scope="col">
              <input aria-label="Selecionar todos os listados" checked={allSelected} className="size-4 accent-[var(--brand-primary)]" onChange={() => setSelected(allSelected ? new Set() : new Set(ids))} type="checkbox" />
            </TableHead>
            <TableHead scope="col">Colaborador</TableHead>
            {showPlacement && <TableHead className="max-md:hidden" scope="col">Unidade</TableHead>}
            {showPlacement && <TableHead className="max-md:hidden" scope="col">Setor</TableHead>}
            <TableHead className="max-sm:hidden" scope="col">Situação</TableHead>
            <TableHead scope="col">Andamento</TableHead>
            <TableHead className="text-right" scope="col"><span className="sr-only">Ações</span></TableHead>
            <TableHead className="sticky right-0 bg-card" scope="col"><span className="sr-only">Excluir</span></TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {visible.map((summary: ParticipantProgressSummary) => {
            const person = summary.participant;
            return <TableRow data-state={selected.has(person.id) ? 'selected' : undefined} key={person.id}>
              <TableCell>
                <input aria-label={`Selecionar ${person.displayName}`} checked={selected.has(person.id)} className="size-4 accent-[var(--brand-primary)]" onChange={() => toggle(person.id)} type="checkbox" />
              </TableCell>
              {/* the name is what the row is found by: it keeps its room, and the table scrolls before it is cut */}
              <TableCell className="min-w-52">
                <div className="flex min-w-0 items-center gap-3">
                  <span aria-hidden="true" className="grid size-9 shrink-0 place-items-center rounded-full bg-accent text-xs font-bold text-accent-foreground">{initials(person.displayName)}</span>
                  <div className="grid min-w-0"><span className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-0.5"><strong className="truncate text-sm">{person.displayName}</strong><LevelBadge level={person.level} /></span><span className="truncate text-xs text-muted-foreground">{person.loginIdentifier}</span></div>
                </div>
              </TableCell>
              {showPlacement && <TableCell className="max-md:hidden text-sm">
                {unitScope.units.length > 0 && person.isActive && !profiles.get(person.id)?.unitId ? <Badge variant="warning">{unplacedName}</Badge> : nameOf(registry.units, profiles.get(person.id)?.unitId)}
              </TableCell>}
              {showPlacement && <TableCell className="max-md:hidden text-sm">{nameOf(registry.sectors, profiles.get(person.id)?.sectorId)}</TableCell>}
              <TableCell className="max-sm:hidden"><Badge variant={person.isActive ? (summary.status === 'completed' ? 'success' : 'default') : 'neutral'}>{statusText[summary.status]}</Badge></TableCell>
              <TableCell>
                <div aria-label={`${summary.overallProgressPercentage}% concluído`} aria-valuemax={100} aria-valuemin={0} aria-valuenow={summary.overallProgressPercentage} className="flex min-w-28 items-center gap-2" role="progressbar">
                  <span aria-hidden="true" className="h-1.5 flex-1 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${summary.overallProgressPercentage}%` }} /></span>
                  <strong className="w-10 text-right text-xs tabular-nums">{summary.overallProgressPercentage}%</strong>
                </div>
              </TableCell>
              <TableCell className="text-right">
                <div className="inline-flex gap-1.5">
                  <Button aria-label={`Ver andamento de ${person.displayName}`} onClick={() => setViewing(person)} size="sm" title="Ver andamento" variant="ghost"><ChartNoAxesColumn className="min-[1600px]:hidden" /><span className="max-[1599px]:sr-only">Ver andamento</span></Button>
                  {may(person, 'Record') && <Button aria-label={`Editar ${person.displayName}`} onClick={() => (readOnly ? explain('closed') : setEditing(person))} size="sm" variant="outline">{readOnly ? <Lock /> : <Pencil />} Editar</Button>}
                  {(delegable(person) || (canAppoint && person.isActive && person.level !== 'Administrator')) && <DropdownMenu modal={false}>
                    <DropdownMenuTrigger asChild><Button aria-label={`Ações de ${person.displayName}`} size="icon-sm" variant="ghost"><MoreHorizontal /></Button></DropdownMenuTrigger>
                    <DropdownMenuContent>
                      {delegable(person) && <DropdownMenuItem onSelect={() => rowAccountAction(person, 'delegate')}><MapPinned /> {person.level === 'Coordinator' ? 'Mudar coordenação' : 'Delegar coordenação'}</DropdownMenuItem>}
                      {canAppoint && <DropdownMenuItem onSelect={() => rowAccountAction(person, 'promote')}>{readOnly ? <Lock /> : <ShieldCheck />} Tornar administrador</DropdownMenuItem>}
                    </DropdownMenuContent>
                  </DropdownMenu>}
                </div>
              </TableCell>
              {/* held at the right edge: never hidden by the table scroll */}
              <TableCell className="sticky right-0 bg-card">{person.isActive && may(person, 'Account') && <Button aria-label={`Excluir ${person.displayName}`} onClick={() => rowAccountAction(person, 'delete')} size="sm" variant="danger">{readOnly ? <Lock /> : <Trash2 />} <span className="max-sm:sr-only">Excluir</span></Button>}</TableCell>
            </TableRow>;
          })}
        </TableBody>
      </Table>
    </>}

    {editing && <EditCollaboratorDialog onClose={() => setEditing(null)} onSaved={edited} person={editing} profiles={profiles ? [...profiles.values()] : []} profile={profiles ? (profiles.get(editing.id) ?? { id: editing.id, registrationNumber: null, email: null, phone: null, unitId: null, sectorId: null }) : undefined} registry={registry} />}
    {placing && registry && profiles && <PlacementDialog onClose={() => setPlacing(false)} onRegistryChanged={setRegistry} people={placeable.map(person => person.id)} profiles={profiles} registry={registry}
      onSaved={async (message, people) => { setPlacing(false); setSelected(new Set()); setError(''); setNotice(message); await load(); if (people.length > 0 && canDelegate) setMoved({ people, message }); }} />}
    {moved && <MovedCoordinatorsDialog moved={moved.people} onDone={async message => { setMoved(null); if (message) { setNotice(`${moved.message} ${message}`); await load(); } }} />}
    {accountAction === 'delegate' && <DelegateDialog onClose={() => setAccountAction(null)} onDone={accountsChanged} people={chosen.filter(delegable).map(about)} />}
    {accountAction === 'promote' && <PromoteDialog onClose={() => setAccountAction(null)} onDone={accountsChanged} people={chosen} />}
    {accountAction === 'password' && <ResetPasswordsDialog onClose={() => setAccountAction(null)} onDone={accountsChanged} people={removable} />}
    {accountAction === 'delete' && <DeleteAccountsDialog onClose={() => setAccountAction(null)} onDone={accountsChanged} people={removable} />}
    {viewing && <ProgressDialog onClose={() => setViewing(null)} person={viewing} trainingId={training.selectedId} />}
    {adding && <AddCollaboratorsDialog onClose={() => setAdding(false)} onCreated={refreshWith} />}
  </Page>;
}
