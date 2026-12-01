import { Award, CheckCircle2, ChevronDown, ChevronLeft, ChevronRight, Clock3, ExternalLink, FileSpreadsheet, PlayCircle, Search, Users, type LucideIcon } from 'lucide-react';
import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  certificatePdfUrl, getCompanyRegistry, listAllParticipants, listCompanyCertificates, listLearningParticipation, listParticipantProfiles,
  NO_UNIT, type CompanyCertificate, type CompanyRegistry, type LearningParticipantProgress, type ParticipantProfile,
} from './api';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import {
  participantProgressStatuses,
  receiving,
  summarizeCompanyProgress,
  summarizeParticipants,
  type CompanyLearningOverview,
  type ParticipantProgressFilter,
} from './participantProgress';
import {
  completionsByDate,
  formatDuration,
  formatShortDate,
  parseDateKey,
  statusColors,
  statusLabels,
  statusShortLabels,
  toParticipantRows,
  type ParticipantRow,
} from './dashboard/companyDashboardData';
import { Badge } from '@/components/ui/badge';
import { Button, buttonVariants } from '@/components/ui/button';
import { Input, NativeSelect } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { cn } from '@/lib/utils';
import UnplacedNotice, { PlaceUnplaced } from './collaborators/UnplacedNotice';
import FirstCoordinationCard from './coordination/FirstCoordinationCard';
import { activeParticipantsByDay, totalWatchedMilliseconds } from './dashboard/activity';
import { byUnit } from './dashboard/byUnit';
import { ColumnChart, Donut, type ColumnPoint } from './dashboard/charts';
import LoadingState from './LoadingState';
import PlanStrip from './plans/PlanStrip';
import { TrainingSelect } from './trainings/TrainingSelect';
import { inPlace, unplacedName, useUnitScope } from './trainings/unitScope';
import { forWhom, useAudiences } from './trainings/useAudiences';
import { filterByTraining, useTrainingFilter } from './trainings/useTrainingFilter';

const PAGE_SIZE = 8;
/** Série única "concluído": mesma cor do status Concluiu, para as duas leituras baterem. */
const COMPLETION_COLOR = statusColors.completed;
// people coming in: the blue of the reference palette, validated against the status green (it is not a status)
const ACTIVITY_COLOR = '#2a78d6';

const progressBar = cn(
  'h-1.5 w-full appearance-none overflow-hidden rounded-full border-0 bg-muted',
  '[&::-webkit-progress-bar]:bg-muted [&::-webkit-progress-value]:rounded-full [&::-webkit-progress-value]:bg-[var(--meter)]',
  '[&::-moz-progress-bar]:rounded-full [&::-moz-progress-bar]:bg-[var(--meter)]',
);

const pluralize = (count: number, one: string, many: string) => `${count.toLocaleString('pt-BR')} ${count === 1 ? one : many}`;

/** What each person has finished, on average, of the videos they have: "1,4 de 5". */
function videosPerPerson(rows: readonly ParticipantRow[]): string {
  const people = rows.filter(row => row.lessonCount > 0);
  const average = (videos: (row: ParticipantRow) => number) =>
    (people.reduce((sum, row) => sum + videos(row), 0) / Math.max(1, people.length)).toLocaleString('pt-BR', { maximumFractionDigits: 1 });
  return `${average(row => row.completedLessonCount)} de ${average(row => row.lessonCount)}`;
}

const noRows: LearningParticipantProgress[] = [];

interface DashboardData {
  overview: CompanyLearningOverview;
  rows: ParticipantRow[];
  participation: LearningParticipantProgress[];
  /** How many people with access do not receive the training: they are in no number of the page. */
  outside: number;
}

export default function TenantLearningDashboardPage({
  companyName = 'Empresa',
  brandColor,
  personId,
}: { companyName?: string; brandColor?: string; /** Who is looking: a coordinator's first time is theirs alone. */ personId?: string }) {
  const [loaded, setLoaded] = useState<{ participants: Awaited<ReturnType<typeof listAllParticipants>>; participation: LearningParticipantProgress[] } | null>(null);
  const training = useTrainingFilter(loaded?.participation ?? noRows);
  const audiences = useAudiences();
  const navigate = useNavigate();
  const [notice, setNotice] = useState('');
  // with a unit chosen at the top, every number is about its people (where each one is comes apart: without it, the whole company)
  const unitScope = useUnitScope();
  const { place } = unitScope;
  // asked again when people are placed from here
  const [placed, setPlaced] = useState(0);
  const [profiles, setProfiles] = useState<ReadonlyMap<string, ParticipantProfile> | null>(null);
  useEffect(() => {
    let current = true;
    (place ? listParticipantProfiles(place) : listParticipantProfiles()).then(
      list => { if (current) setProfiles(Array.isArray(list) ? new Map(list.map(item => [item.id, item])) : null); },
      () => { if (current) setProfiles(null); });
    return () => { current = false; };
  }, [place, placed]);
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  useEffect(() => { getCompanyRegistry().then(loaded => setRegistry(Array.isArray(loaded?.units) ? loaded : null), () => setRegistry(null)); }, []);
  // unit and sector of each person by name, for the spreadsheet
  const placement = useMemo(() => {
    if (!profiles || !registry || registry.units.length + registry.sectors.length === 0) return undefined;
    const name = (items: { id: string; name: string }[], id: string | null) => items.find(item => item.id === id)?.name ?? '—';
    return new Map([...profiles].map(([id, profile]) => [id, { unit: name(registry.units, profile.unitId), sector: name(registry.sectors, profile.sectorId) }]));
  }, [profiles, registry]);
  // every number of the page (cards, charts, table, spreadsheet) is about the training chosen and only who receives it, so
  // one person's finished SIPAT does not hide a fire drill not started, and who does not receive it weighs on nothing
  const data = useMemo<DashboardData | null>(() => {
    if (!loaded) return null;
    const here = inPlace(profiles ?? new Map(), profiles ? place : null);
    const { people, rows: participation, outside } = receiving(loaded.participants.filter(person => here(person.id)), filterByTraining(loaded.participation, training.selectedId));
    return {
      overview: summarizeCompanyProgress(people, participation),
      rows: toParticipantRows(summarizeParticipants(people, participation)),
      participation,
      outside: outside.length,
    };
  }, [loaded, training.selectedId, profiles, place]);
  // who the training on screen is for, in a company that has units to tell apart
  const groups = training.current ? audiences.get(training.current.id) : undefined;
  const audience = groups && registry && unitScope.units.length > 0 ? forWhom(groups, registry) : null;
  // who coordinates each unit, for the column of the board of units; only the administration has them
  const coordinators = useMemo(() => {
    const byUnitId = new Map<string, string[]>();
    for (const person of registry?.coordinators ?? []) byUnitId.set(person.unitId, [...(byUnitId.get(person.unitId) ?? []), person.name]);
    return byUnitId;
  }, [registry]);
  // each person's certificates, for the column of the table: of the training chosen, or all of them; without them (the
  // call failed), the table goes on without the column
  const [certificates, setCertificates] = useState<CompanyCertificate[] | null>(null);
  useEffect(() => {
    let current = true;
    Promise.resolve().then(() => (place ? listCompanyCertificates(place) : listCompanyCertificates())).then(
      list => { if (current) setCertificates(Array.isArray(list) ? list : null); },
      () => { if (current) setCertificates(null); });
    return () => { current = false; };
  }, [place]);
  const certificatesByPerson = useMemo(() => {
    if (!certificates) return undefined;
    const byPerson = new Map<string, CompanyCertificate[]>();
    for (const certificate of filterByTraining(certificates, training.selectedId)) {
      byPerson.set(certificate.participantId, [...(byPerson.get(certificate.participantId) ?? []), certificate]);
    }
    for (const list of byPerson.values()) list.sort((a, b) => b.issuedAt.localeCompare(a.issuedAt));
    return byPerson;
  }, [certificates, training.selectedId]);
  // how each unit that receives it is doing, while the whole company is on screen; a unit put away is still where its people are
  const unitRows = useMemo(
    () => data && profiles && unitScope.active && place === null ? byUnit(data.rows, profiles, registry?.units ?? unitScope.units) : [],
    [data, profiles, unitScope.active, place, unitScope.units, registry],
  );
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');
  const [exportState, setExportState] = useState<{ busy: boolean; message: string }>({ busy: false, message: '' });

  const lastLoad = useRef(0);
  const loadOverview = useCallback(async () => {
    setIsLoading(true);
    setError('');
    const asked = ++lastLoad.current;
    try {
      // with a unit chosen at the top, the server sends its people only
      const [participants, participation] = await Promise.all([place ? listAllParticipants(place) : listAllParticipants(), place ? listLearningParticipation(place) : listLearningParticipation()]);
      if (asked !== lastLoad.current) return;
      setLoaded({ participants, participation });
    } catch (loadError) {
      if (asked !== lastLoad.current) return;
      setError(loadError instanceof Error ? loadError.message : 'Não foi possível carregar o painel.');
    } finally {
      // the answer for a unit that is no longer the one chosen changes nothing on screen
      if (asked === lastLoad.current) setIsLoading(false);
    }
  }, [place]);

  useEffect(() => { void loadOverview(); }, [loadOverview]);

  const afterPlacing = async (message: string) => { setNotice(message); setPlaced(value => value + 1); await loadOverview(); };

  const exportExcel = async () => {
    if (!data) return;
    setExportState({ busy: true, message: '' });
    try {
      const { downloadCompanyExcelReport } = await import('./dashboard/companyExcelReport');
      const fileName = await downloadCompanyExcelReport({ companyName, brandColor, ...data, placement, audience: audience ?? undefined,
        trainingTitle: [training.selected?.title, unitScope.unplaced ? unplacedName : unitScope.unit?.name].filter(Boolean).join(' · ') || undefined });
      setExportState({ busy: false, message: `Relatório ${fileName} baixado.` });
    } catch (exportError) {
      setExportState({
        busy: false,
        message: exportError instanceof Error ? `Não foi possível gerar o Excel: ${exportError.message}` : 'Não foi possível gerar o Excel.',
      });
    }
  };

  const overview = data?.overview;
  const completedCount = overview?.participantDistribution.find(({ status }) => status === 'completed')?.count ?? 0;

  return (
    <div className="page-content">
      <Page>
        <PageHeader
          actions={(
            <>
              <Button disabled={isLoading} onClick={() => void loadOverview()} variant="outline">Atualizar</Button>
              <Button disabled={isLoading || !data || exportState.busy} onClick={() => void exportExcel()} variant="outline">
                <FileSpreadsheet />
                {exportState.busy ? 'Gerando Excel...' : 'Baixar relatório Excel'}
              </Button>
              <Link className={buttonVariants()} to="/admin/learning">Ver colaboradores</Link>
            </>
          )}
          description={unitScope.mine ? `Acompanhe o progresso de quem é ${unitScope.units.length === 1 ? 'da sua unidade' : 'das suas unidades'} em cada treinamento.` : 'Acompanhe o progresso dos colaboradores em cada treinamento da sua empresa.'}
          eyebrow={unitScope.mine ? (unitScope.units.length > 1 ? 'GESTÃO DAS UNIDADES' : 'GESTÃO DA UNIDADE') : 'GESTÃO DA EMPRESA'}
          title="Visão geral"
        />

        <TrainingSelect audience={audience} onChange={training.setSelectedId} trainings={training.trainings} value={training.selectedId} />

        {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
        {exportState.message && (
          <p aria-live="polite" className="m-0 text-sm text-muted-foreground" role="status">{exportState.message}</p>
        )}

        {error && (
          <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
            <p className="m-0 text-sm font-medium text-destructive">{error}</p>
            <Button onClick={() => void loadOverview()} size="sm" variant="outline">Tentar novamente</Button>
          </div>
        )}

        {personId && <FirstCoordinationCard personId={personId} />}
        <UnplacedNotice onPlaced={afterPlacing} onSee={() => navigate('/admin/learning')} />
        <PlanStrip />

        {isLoading ? (
          <LoadingState className="list-state">Carregando o progresso...</LoadingState>
        ) : data && overview && (
          <>
            <section aria-label="Indicadores de aprendizagem da empresa" className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,13.5rem),1fr))] gap-4">
              <SummaryCard icon={Users} label={training.current ? 'Recebem o treinamento' : 'Recebem algum treinamento'}
                note={[unitScope.unit?.name, data.outside > 0 ? pluralize(data.outside, 'pessoa com acesso não recebe', 'pessoas com acesso não recebem') : 'Todos os que têm acesso'].filter(Boolean).join(' · ')}
                value={overview.participantCount.toLocaleString('pt-BR')} />
              <SummaryCard
                icon={CheckCircle2}
                label={training.current ? 'Concluíram' : 'Concluíram tudo'}
                note={`${completedCount.toLocaleString('pt-BR')} de ${overview.participantCount.toLocaleString('pt-BR')} · ${pluralize(overview.completedTrackCount, 'dia concluído', 'dias concluídos')}`}
                value={`${overview.participantCount > 0 ? Math.round((completedCount / overview.participantCount) * 100) : 0}%`}
              />
              <SummaryCard
                icon={PlayCircle}
                label="Vídeos por pessoa"
                note={overview.lessonCount === 0 ? 'Nenhum vídeo entregue' : `Em média, ${overview.overallProgressPercentage}% dos vídeos concluídos`}
                progress={overview.overallProgressPercentage}
                value={videosPerPerson(data.rows)}
              />
              <SummaryCard icon={Clock3} label="Tempo assistido" note="Somando todos os que recebem" value={formatDuration(totalWatchedMilliseconds(data.participation))} />
            </section>

            {/* only when someone is in a unit: a company with no unit in use has nothing to compare */}
            {unitRows.some(row => row.unitId !== null) && <Panel count={pluralize(unitRows.filter(row => row.unitId !== null).length, 'unidade', 'unidades')} id="by-unit-title" title="Por unidade">
              <div className="overflow-x-auto">
                <table aria-labelledby="by-unit-title" className="m-0 w-full min-w-[34rem] border-collapse text-sm">
                  <thead>
                    <tr className="text-left text-xs font-semibold text-muted-foreground [&>th]:px-2 [&>th]:pb-2">
                      <th scope="col">Unidade</th>
                      {!unitScope.mine && <th scope="col">Coordenador</th>}
                      <th className="text-right" scope="col">Pessoas</th>
                      <th className="text-right" scope="col">Concluíram</th>
                      <th className="text-right" scope="col">Em andamento</th>
                      <th className="text-right" scope="col">Não iniciaram</th>
                      <th className="w-40" scope="col">Concluído</th>
                    </tr>
                  </thead>
                  <tbody>
                    {unitRows.map(row => <tr className={cn('border-t border-border [&>td]:px-2 [&>td]:py-2.5', row.unitId === null && 'border-t-2 bg-warning-soft/50')} key={row.unitId ?? 'none'}>
                      <td>
                        {/* the row is the way into the unit: it chooses it on the switch at the top (one put away is not there to be chosen) */}
                        {row.unitId === null || unitScope.units.some(unit => unit.id === row.unitId)
                          ? <button className="m-0 cursor-pointer border-0 bg-transparent p-0 text-left text-sm font-semibold text-primary underline-offset-2 hover:underline"
                            onClick={() => unitScope.setPlace(row.unitId ?? NO_UNIT)} title={`Ver só ${row.name}`} type="button">{row.name}</button>
                          : <span className="text-muted-foreground">{row.name} <span className="text-xs">desativada</span></span>}
                        {row.unitId === null && <PlaceUnplaced className="ml-2" onError={setError} onPlaced={afterPlacing} size="sm" variant="ghost" />}
                      </td>
                      {!unitScope.mine && <td className="max-w-56">
                        {row.unitId === null ? <span className="text-muted-foreground">—</span>
                          : (coordinators.get(row.unitId) ?? []).length > 0 ? <span className="line-clamp-2">{coordinators.get(row.unitId)!.join(', ')}</span>
                            : <Link className="text-warning underline-offset-2 hover:underline" to="/admin/administracao">Sem coordenador</Link>}
                      </td>}
                      <td className="text-right tabular-nums">{row.people}</td>
                      <td className="text-right tabular-nums">{row.completed}</td>
                      <td className="text-right tabular-nums">{row.inProgress}</td>
                      <td className="text-right tabular-nums">{row.notStarted}</td>
                      <td>
                        <div aria-label={`${row.completedPercent}% concluído`} aria-valuemax={100} aria-valuemin={0} aria-valuenow={row.completedPercent} className="flex items-center gap-2" role="progressbar">
                          <span aria-hidden="true" className="h-1.5 flex-1 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${row.completedPercent}%` }} /></span>
                          <strong className="w-10 text-right text-xs tabular-nums">{row.completedPercent}%</strong>
                        </div>
                      </td>
                    </tr>)}
                  </tbody>
                </table>
              </div>
            </Panel>}

            <section aria-label="Progresso de todos os participantes" className="grid gap-4 lg:grid-cols-2">
              <Panel count={pluralize(overview.participantCount, 'recebe', 'recebem')} id="participant-distribution-title" title="Situação de quem recebe">
                {overview.participantCount === 0 ? (
                  <p className="m-0 text-sm text-muted-foreground">Ninguém recebe este treinamento ainda.</p>
                ) : (
                  <StatusBreakdown overview={overview} />
                )}
              </Panel>

              <Panel count="Por data" id="completion-timeline-title" title="Ritmo de conclusão">
                <CompletionTimeline participation={data.participation} />
              </Panel>
            </section>

            <section aria-label="Engajamento e conclusão por dia" className="grid gap-4 lg:grid-cols-2">
              <Panel count="Últimos 14 dias" id="recent-activity-title" title="Engajamento">
                <RecentActivity participation={data.participation} />
              </Panel>

              <Panel count={pluralize(overview.trackProgress.length, 'dia', 'dias')} id="track-progress-title" title="Conclusão média por dia">
                {overview.trackProgress.length === 0 ? (
                  <EmptyState description="Quando um treinamento for publicado, a evolução média de cada dia aparecerá aqui." title="Nenhum dia entregue" />
                ) : (
                  <TrackMeterList overview={overview} />
                )}
              </Panel>
            </section>

            <Panel count={pluralize(overview.participantCount, 'colaborador', 'colaboradores')} id="company-participants-title" title={unitScope.mine ? 'Colaboradores' : `Colaboradores da ${companyName}`}>
              {overview.participantCount === 0 && data.outside > 0 ? (
                <EmptyState
                  action={<Link className={buttonVariants({ variant: 'outline' })} to="/admin/learning">Ver os colaboradores</Link>}
                  description="Quem receber um treinamento publicado aparece aqui, com o andamento de cada um."
                  title="Ninguém recebe um treinamento ainda"
                />
              ) : overview.participantCount === 0 ? (
                <EmptyState
                  action={<Link className={buttonVariants({ variant: 'outline' })} to="/admin/learning">Adicionar colaboradores</Link>}
                  description="Cadastre ou importe os colaboradores para acompanhar o progresso."
                  title="Ainda não há colaboradores"
                />
              ) : (
                <ParticipantsTable certificates={certificatesByPerson} overview={overview} rows={data.rows} />
              )}
            </Panel>
          </>
        )}
      </Page>
    </div>
  );
}

function Panel({ id, title, count, children }: { id: string; title: string; count: string; children: ReactNode }) {
  return (
    <article aria-labelledby={id} className="grid min-w-0 content-start gap-5 rounded-lg bg-card p-5 shadow-card">
      <div className="flex items-center justify-between gap-3">
        <h2 className="m-0 text-base font-semibold" id={id}>{title}</h2>
        <Badge>{count}</Badge>
      </div>
      {children}
    </article>
  );
}

// ── Colaboradores (tabela paginada) ─────────────────────────────────────────

/** `certificates`: each person's, by id; absent, the table has no Certificado column. */
function ParticipantsTable({ rows, overview, certificates }: {
  rows: readonly ParticipantRow[];
  overview: CompanyLearningOverview;
  certificates?: ReadonlyMap<string, CompanyCertificate[]>;
}) {
  const columns = ['Colaborador', 'Situação', 'Dias concluídos', 'Progresso', 'Tempo assistido', 'Último acesso', ...(certificates ? ['Certificado'] : [])];
  const [query, setQuery] = useState('');
  const [status, setStatus] = useState<ParticipantProgressFilter>('all');
  const [page, setPage] = useState(0);

  const filtered = useMemo(() => {
    const needle = normalize(query);
    return rows.filter((row) => (status === 'all' || row.status === status)
      && (!needle || normalize(row.displayName).includes(needle) || normalize(row.loginIdentifier).includes(needle)));
  }, [query, rows, status]);

  const pageCount = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
  const currentPage = Math.min(page, pageCount - 1);
  const visible = filtered.slice(currentPage * PAGE_SIZE, (currentPage + 1) * PAGE_SIZE);
  const first = filtered.length === 0 ? 0 : currentPage * PAGE_SIZE + 1;
  const last = currentPage * PAGE_SIZE + visible.length;

  return (
    <div className="grid gap-4">
      <div className="flex flex-wrap items-center gap-3">
        <label className="relative min-w-[min(100%,16rem)] flex-1">
          <span className="sr-only">Buscar colaborador</span>
          <Search aria-hidden="true" className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input
            className="pl-9"
            onChange={(event) => { setQuery(event.target.value); setPage(0); }}
            placeholder="Buscar por nome ou login"
            type="search"
            value={query}
          />
        </label>
        <label className="w-full sm:w-60">
          <span className="sr-only">Filtrar por situação</span>
          <NativeSelect
            onChange={(event) => { setStatus(event.target.value as ParticipantProgressFilter); setPage(0); }}
            value={status}
          >
            <option value="all">Todas as situações ({rows.length})</option>
            {participantProgressStatuses.map((item) => {
              const count = overview.participantDistribution.find((entry) => entry.status === item)?.count ?? 0;
              return count > 0 ? <option key={item} value={item}>{statusShortLabels[item]} ({count})</option> : null;
            })}
          </NativeSelect>
        </label>
      </div>

      <div className="overflow-x-auto">
        <table aria-label="Colaboradores da empresa" className={cn('m-0 w-full border-collapse text-sm', certificates ? 'min-w-[48rem]' : 'min-w-[44rem]')}>
          <thead>
            <tr className="border-b border-border">
              {columns.map((label, index) => (
                <th
                  className={cn(
                    'h-9 whitespace-nowrap px-3 text-[0.6875rem] font-semibold uppercase tracking-[0.06em] text-muted-foreground',
                    index >= 4 ? 'text-right' : 'text-left',
                  )}
                  key={label}
                  scope="col"
                >
                  {label}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {visible.length === 0 ? (
              <tr>
                <td className="px-3 py-10 text-center text-sm text-muted-foreground" colSpan={columns.length}>Nenhum colaborador encontrado com esses filtros.</td>
              </tr>
            ) : visible.map((row) => (
              <tr className="border-b border-border last:border-0 hover:bg-muted/50" key={row.id}>
                <td className="px-3 py-2.5">
                  <div className="grid min-w-44">
                    <strong className="font-semibold">{row.displayName}</strong>
                    <span className="text-xs text-muted-foreground">{row.loginIdentifier}</span>
                  </div>
                </td>
                <td className="px-3 py-2.5">
                  <span className="inline-flex items-center gap-2 whitespace-nowrap">
                    <span aria-hidden="true" className="size-2 rounded-full" style={{ backgroundColor: statusColors[row.status] }} />
                    {statusShortLabels[row.status]}
                  </span>
                </td>
                <td className="px-3 py-2.5 tabular-nums">
                  {row.assignedTrackCount === 0 ? <span className="text-muted-foreground">—</span> : `${row.completedTrackCount} de ${row.assignedTrackCount}`}
                </td>
                <td className="px-3 py-2.5">
                  <div className="flex items-center gap-2.5">
                    <progress
                      aria-label={`${row.displayName}: ${row.progressPercentage}% das aulas`}
                      className={cn(progressBar, 'w-28')}
                      max={100}
                      style={{ '--meter': COMPLETION_COLOR } as React.CSSProperties}
                      value={row.progressPercentage}
                    />
                    <span className="w-9 text-right text-xs tabular-nums text-muted-foreground">{row.progressPercentage}%</span>
                  </div>
                </td>
                <td className="px-3 py-2.5 text-right tabular-nums">{row.watchedMilliseconds > 0 ? formatDuration(row.watchedMilliseconds) : <span className="text-muted-foreground">—</span>}</td>
                <td className="px-3 py-2.5 text-right tabular-nums">{formatShortDate(row.lastAccessedAt)}</td>
                {certificates && <td className="px-3 py-2.5 text-right">
                  <PersonCertificates certificates={certificates.get(row.id) ?? []} name={row.displayName} />
                </td>}
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <nav aria-label="Paginação dos colaboradores" className="flex flex-wrap items-center justify-between gap-3">
        <span className="text-xs tabular-nums text-muted-foreground">
          {filtered.length === 0 ? 'Nenhum resultado' : `Mostrando ${first}–${last} de ${filtered.length}`}
        </span>
        <div className="flex items-center gap-2">
          <Button
            aria-label="Página anterior"
            disabled={currentPage === 0}
            onClick={() => setPage(currentPage - 1)}
            size="sm"
            variant="outline"
          >
            <ChevronLeft /> Anterior
          </Button>
          <span className="min-w-24 text-center text-xs tabular-nums text-muted-foreground">Página {currentPage + 1} de {pageCount}</span>
          <Button
            aria-label="Próxima página"
            disabled={currentPage >= pageCount - 1}
            onClick={() => setPage(currentPage + 1)}
            size="sm"
            variant="outline"
          >
            Próxima <ChevronRight />
          </Button>
        </div>
      </nav>
    </div>
  );
}

// ── Situação: rosca com o percentual de quem concluiu no centro ─────────────

function StatusBreakdown({ overview }: { overview: CompanyLearningOverview }) {
  const total = overview.participantCount;
  const parts = overview.participantDistribution.filter(({ count }) => count > 0);
  const percent = (count: number) => (total > 0 ? Math.round((count / total) * 100) : 0);
  const completed = overview.participantDistribution.find(({ status }) => status === 'completed')?.count ?? 0;

  return (
    <div className="grid items-center gap-6 sm:grid-cols-[minmax(0,13rem)_minmax(0,1fr)]">
      <Donut
        ariaLabel={`Distribuição do progresso de ${total} ${total === 1 ? 'pessoa' : 'pessoas'}: ${parts.map(({ status, count }) => `${statusLabels[status]} ${count} (${percent(count)}%)`).join(', ')}`}
        caption={`concluíram · ${completed} de ${total}`}
        center={`${percent(completed)}%`}
        slices={parts.map(({ status, count }) => ({ key: status, label: statusLabels[status], count, color: statusColors[status] }))}
      />
      <ul aria-label="Legenda do progresso" className="m-0 grid list-none gap-3 p-0">
        {parts.map(({ status, count }) => (
          <li className="grid grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-2.5 text-sm" key={status}>
            <span aria-hidden="true" className="size-2.5 rounded-full" style={{ backgroundColor: statusColors[status] }} />
            <span>{statusLabels[status]}</span>
            <strong className="tabular-nums">{count} <span className="font-normal text-muted-foreground">({percent(count)}%)</span></strong>
          </li>
        ))}
      </ul>
    </div>
  );
}

// ── Ritmo de conclusão: colunas por data ────────────────────────────────────

const dateLabel = (key: string, options: Intl.DateTimeFormatOptions) => parseDateKey(key).toLocaleDateString('pt-BR', options);
const columnPoints = (series: readonly { date: string; count: number }[]): ColumnPoint[] => series.map((point) => ({
  key: point.date, count: point.count,
  label: dateLabel(point.date, { day: '2-digit', month: '2-digit' }),
  longLabel: dateLabel(point.date, { weekday: 'long', day: '2-digit', month: '2-digit' }),
}));

function CompletionTimeline({ participation }: { participation: readonly LearningParticipantProgress[] }) {
  const series = useMemo(() => completionsByDate(participation), [participation]);

  if (series.length === 0) {
    return (
      <EmptyState
        className="py-8"
        description="Assim que alguém concluir um dia de treinamento, as conclusões aparecem aqui por data."
        title="Nenhuma conclusão ainda"
      />
    );
  }

  const total = series.reduce((sum, point) => sum + point.count, 0);
  const peak = series.reduce((best, point) => (point.count > best.count ? point : best), series[0]);

  return (
    <div className="grid gap-4">
      <div className="grid gap-1">
        <strong className="text-4xl font-semibold tracking-tight">{total.toLocaleString('pt-BR')}</strong>
        <span className="text-sm text-muted-foreground">
          dias concluídos · pico em {dateLabel(peak.date, { weekday: 'short', day: '2-digit', month: '2-digit' })} ({peak.count})
        </span>
      </div>
      <ColumnChart
        ariaLabel={`Dias concluídos por data: ${series.map((point) => `${dateLabel(point.date, { day: '2-digit', month: '2-digit' })} ${point.count}`).join(', ')}`}
        color={COMPLETION_COLOR}
        points={columnPoints(series)}
        unit={(count) => `${count} ${count === 1 ? 'dia concluído' : 'dias concluídos'}`}
      />
    </div>
  );
}

// ── Engajamento: quem entrou em cada um dos últimos 14 dias ─────────────────

function RecentActivity({ participation }: { participation: readonly LearningParticipantProgress[] }) {
  const series = useMemo(() => activeParticipantsByDay(participation, 14), [participation]);
  const today = series.at(-1)?.count ?? 0;
  const week = new Set(participation
    .filter((row) => row.lastAccessedAt && Date.now() - new Date(row.lastAccessedAt).getTime() < 7 * 86_400_000)
    .map((row) => row.participantId)).size;

  return (
    <div className="grid gap-4">
      <div className="grid grid-cols-2 gap-4">
        <div className="grid gap-1">
          <strong className="text-4xl font-semibold tracking-tight tabular-nums">{today}</strong>
          <span className="text-sm text-muted-foreground">{today === 1 ? 'pessoa entrou hoje' : 'pessoas entraram hoje'}</span>
        </div>
        <div className="grid gap-1">
          <strong className="text-4xl font-semibold tracking-tight tabular-nums">{week}</strong>
          <span className="text-sm text-muted-foreground">nos últimos 7 dias</span>
        </div>
      </div>
      <ColumnChart
        ariaLabel={`Pessoas que entraram por dia, últimos 14 dias: ${series.map((point) => `${dateLabel(point.date, { day: '2-digit', month: '2-digit' })} ${point.count}`).join(', ')}`}
        color={ACTIVITY_COLOR}
        height="h-28"
        points={columnPoints(series)}
        unit={(count) => `${count} ${count === 1 ? 'pessoa entrou' : 'pessoas entraram'}`}
      />
    </div>
  );
}

// ── Conclusão por dia: lista de medidores ───────────────────────────────────

function TrackMeterList({ overview }: { overview: CompanyLearningOverview }) {
  const tracks = [...overview.trackProgress].sort((first, second) =>
    first.averageProgressPercentage - second.averageProgressPercentage || first.trackTitle.localeCompare(second.trackTitle, 'pt-BR'));

  return (
    <div className="grid gap-3">
      <p className="m-0 text-xs text-muted-foreground">Do menor para o maior progresso médio: os primeiros pedem atenção.</p>
      <ul className="m-0 grid list-none gap-x-8 gap-y-4 p-0">
        {tracks.map((track) => (
          <li className="grid gap-1.5" key={track.trackId}>
            <div className="flex flex-wrap items-baseline justify-between gap-x-3 gap-y-0.5">
              <strong className="text-sm font-semibold">{track.trackTitle}</strong>
              <span className="text-xs tabular-nums text-muted-foreground">
                {track.completedParticipantCount}/{track.participantCount} concluíram · {track.averageProgressPercentage}%
              </span>
            </div>
            <progress
              aria-label={`${track.trackTitle}: ${track.averageProgressPercentage}% de progresso médio`}
              className={progressBar}
              max={100}
              style={{ '--meter': COMPLETION_COLOR } as React.CSSProperties}
              value={track.averageProgressPercentage}
            />
          </li>
        ))}
      </ul>
    </div>
  );
}

function SummaryCard({ icon: Icon, label, value, note, progress }: { icon: LucideIcon; label: string; value: string; note?: string; progress?: number }) {
  return (
    <article className="grid content-start gap-2 rounded-xl bg-card px-5 py-4 shadow-card">
      <div className="flex items-center justify-between gap-3">
        <span className="text-[0.8125rem] font-medium text-muted-foreground">{label}</span>
        <span aria-hidden="true" className="grid size-8 place-items-center rounded-full bg-muted text-foreground"><Icon className="size-4" /></span>
      </div>
      <strong className="text-3xl font-semibold tracking-tight tabular-nums">{value}</strong>
      {progress !== undefined && (
        <progress
          aria-label={`${label}: ${progress}%`}
          className={progressBar}
          max={100}
          style={{ '--meter': COMPLETION_COLOR } as React.CSSProperties}
          value={progress}
        />
      )}
      {note && <small className="text-xs text-muted-foreground">{note}</small>}
    </article>
  );
}

function normalize(value: string): string {
  return value.trim().normalize('NFD').replace(/[̀-ͯ]/g, '').toLocaleLowerCase('pt-BR');
}

// the date printed on the certificate
const issuedOn = (value: string) => new Date(value).toLocaleDateString('pt-BR', { timeZone: 'UTC' });

/** The medal of a certificate: a green coin with a ring, so two of them overlap cleanly. */
function Medal() {
  return (
    <span aria-hidden="true" className="grid size-6 shrink-0 place-items-center rounded-full bg-accent text-primary ring-2 ring-card">
      <Award className="size-3.5! text-primary!" />
    </span>
  );
}

const pill = cn(
  'm-0 inline-flex min-w-0 items-center gap-2 rounded-full border border-border bg-card py-1 pl-1 text-left no-underline',
  'cursor-pointer transition-colors hover:border-primary/40 hover:bg-accent data-[state=open]:border-primary/40 data-[state=open]:bg-accent',
  'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
);

/**
 * A person's certificates in the table, shown as what they are: the certificate itself (its medal and the date it was
 * issued; the training is the one chosen at the top, and its name is in the tooltip), which opens in a new tab (the
 * browser's viewer downloads it from there). Several make one pill that lists them by name.
 */
function PersonCertificates({ certificates, name }: { certificates: readonly CompanyCertificate[]; name: string }) {
  if (certificates.length === 0) return <span className="text-muted-foreground">—</span>;
  if (certificates.length === 1) {
    const [certificate] = certificates;
    return (
      <a aria-label={`Ver o certificado de ${certificate.eventTitle} de ${name}`} className={cn(pill, 'whitespace-nowrap pr-3 text-[0.8125rem] font-semibold tabular-nums text-foreground')}
        href={certificatePdfUrl(certificate.id, true)} rel="noopener noreferrer" target="_blank"
        title={`${certificate.eventTitle} · emitido em ${issuedOn(certificate.issuedAt)}${certificate.isDemonstration ? ' · demonstrativo' : ''}`}>
        <Medal />
        {issuedOn(certificate.issuedAt)}
      </a>
    );
  }
  return (
    <DropdownMenu modal={false}>
      <DropdownMenuTrigger asChild>
        <button aria-label={`Certificados de ${name}`} className={cn(pill, 'whitespace-nowrap pr-2.5 text-[0.8125rem] font-semibold text-foreground')} type="button">
          <span className="flex -space-x-2.5"><Medal /><Medal /></span>
          {certificates.length} certificados
          <ChevronDown aria-hidden="true" className="size-3.5 text-muted-foreground" />
        </button>
      </DropdownMenuTrigger>
      <DropdownMenuContent className="w-[min(21rem,calc(100vw-1.5rem))]">
        <DropdownMenuLabel className="truncate">Certificados de {name}</DropdownMenuLabel>
        {certificates.map(certificate => (
          <DropdownMenuItem asChild key={certificate.id}>
            <a className="no-underline" href={certificatePdfUrl(certificate.id, true)} rel="noopener noreferrer" target="_blank">
              <Medal />
              <span className="grid min-w-0 flex-1 leading-tight">
                <span className="truncate font-semibold text-foreground">{certificate.eventTitle}</span>
                <span className="text-xs tabular-nums text-muted-foreground">Emitido em {issuedOn(certificate.issuedAt)}</span>
              </span>
              <ExternalLink aria-hidden="true" />
            </a>
          </DropdownMenuItem>
        ))}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
