import {
  Award, CalendarClock, CheckCircle2, ChevronDown, ChevronLeft, ChevronRight, CircleDashed, ExternalLink, FileSpreadsheet, Lock, PlayCircle, Search,
  TriangleAlert, Users, type LucideIcon,
} from 'lucide-react';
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
import { byUnit, type UnitGroup } from './dashboard/byUnit';
import { ColumnChart, type ColumnPoint } from './dashboard/charts';
import { StepList, TrainingList } from './dashboard/StepPanels';
import { standingOf, type DayStanding, type Standing } from './dashboard/whereAreThey';
import { dayAndMonth } from './trainings/dayOpening';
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
const percentOf = (part: number, whole: number) => (whole > 0 ? Math.round((part / whole) * 100) : 0);

// how a person is today in the training on screen; the three add up to everyone who receives it
const groupColors: Record<UnitGroup, string> = { ok: statusColors.completed, behind: statusColors['in-progress'], 'not-started': statusColors['not-started'] };
const groupOrder: readonly UnitGroup[] = ['ok', 'behind', 'not-started'];
/** While days are still to open, who did every open day is up to date; once all are open, only who finished is. */
const groupLabels = (standing: Standing): Record<UnitGroup, string> =>
  ({ ok: standing.phase === 'open' ? 'Concluíram' : 'Em dia', behind: 'Com dia pendente', 'not-started': 'Não começaram' });
const peopleOf = (standing: Standing, group: UnitGroup) =>
  (group === 'ok' ? standing.upToDate : group === 'behind' ? standing.behind : standing.notStarted);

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
    // once for the cards and the table: with thousands of people it is the heaviest count of the page
    const summaries = summarizeParticipants(people, participation);
    return {
      overview: summarizeCompanyProgress(people, participation, summaries),
      rows: toParticipantRows(summaries),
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
  // with several trainings on screen there are no days to tell: each training has its own
  const byTraining = training.selectedId === null && training.trainings.length > 1;
  // where each person is, who is up to date and how each day goes: one read of the rows for all of it
  const standing = useMemo(() => (data && !byTraining && data.participation.length > 0 ? standingOf(data.participation) : null), [data, byTraining]);
  const watched = useMemo(() => (data ? totalWatchedMilliseconds(data.participation) : 0), [data]);
  // how each unit that receives it is doing, while the whole company is on screen; a unit put away is still where its people are
  const unitRows = useMemo(() => {
    if (!data || !profiles || !unitScope.active || place !== null) return [];
    const groupOf = standing
      ? (row: ParticipantRow): UnitGroup => (standing.upToDate.has(row.id) ? 'ok' : standing.notStarted.has(row.id) ? 'not-started' : 'behind')
      : (row: ParticipantRow): UnitGroup => (row.status === 'completed' ? 'ok' : row.status === 'in-progress' ? 'behind' : 'not-started');
    return byUnit(data.rows, profiles, registry?.units ?? unitScope.units, groupOf);
  }, [data, profiles, unitScope.active, place, unitScope.units, registry, standing]);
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
  const steps = standing?.steps ?? [];
  // what the list of people below shows: a step of "Onde as pessoas estão" or a group ("group:behind")
  const [filterKey, setFilterKey] = useState<string | null>(null);
  // another training or unit is another list of people
  useEffect(() => setFilterKey(null), [training.selectedId, place]);
  const filter = (() => {
    if (!filterKey || !standing) return null;
    const group = filterKey.startsWith('group:') ? filterKey.slice(6) as UnitGroup : null;
    const chosen = group ? { label: groupLabels(standing)[group], people: peopleOf(standing, group) } : steps.find(item => item.key === filterKey);
    return chosen && chosen.people.size > 0 ? { key: filterKey, label: chosen.label, people: chosen.people } : null;
  })();
  const peopleRef = useRef<HTMLDivElement>(null);
  const chooseFilter = (key: string | null) => {
    setFilterKey(key);
    if (key) peopleRef.current?.scrollIntoView?.({ behavior: 'smooth', block: 'start' });
  };
  const toggleFilter = (key: string) => chooseFilter(filter?.key === key ? null : key);
  const audienceOf = (id: string) => {
    const whom = audiences.get(id);
    return whom && registry && unitScope.units.length > 0 ? forWhom(whom, registry) : null;
  };
  const countOf = (status: string) => overview?.participantDistribution.find(item => item.status === status)?.count ?? 0;
  const people = overview?.participantCount ?? 0;
  const openDays = standing ? standing.days.filter(day => !day.closed).length : 0;
  const nextOpens = standing?.days.find(day => day.closed && day.opensOn)?.opensOn ?? null;
  // the training on screen in one line: where it is today and whose numbers these are
  const strip = data ? [
    unitScope.unit?.name,
    standing?.phase === 'before' && nextOpens ? `Começa em ${dayAndMonth(nextOpens)}` : null,
    standing?.phase === 'running' ? `${openDays} de ${standing.days.length} dias abertos` : null,
    standing?.phase === 'running' && nextOpens ? `O próximo abre em ${dayAndMonth(nextOpens)}` : null,
    standing?.phase === 'open' && standing.days.length > 1 ? 'Todos os dias estão abertos' : null,
    training.current || standing ? pluralize(people, 'pessoa recebe', 'pessoas recebem') : pluralize(people, 'pessoa recebe algum treinamento', 'pessoas recebem algum treinamento'),
    data.outside > 0 ? pluralize(data.outside, 'pessoa com acesso não recebe', 'pessoas com acesso não recebem') : people > 0 ? 'Todos os que têm acesso recebem' : null,
  ].filter((part): part is string => !!part) : [];
  const unitLabels = standing ? groupLabels(standing) : { ok: 'Concluíram', behind: 'Em andamento', 'not-started': 'Não começaram' };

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
            {strip.length > 0 && <p className="-mt-1 m-0 flex flex-wrap items-center gap-x-2 gap-y-1 text-sm text-muted-foreground">
              {strip.map((part, index) => <span className="inline-flex items-center gap-2" key={part}>
                {index > 0 && <span aria-hidden="true">·</span>}
                <span className={index === 0 && unitScope.unit ? 'font-semibold text-foreground' : undefined}>{part}</span>
              </span>)}
            </p>}

            <section aria-label="Indicadores de aprendizagem da empresa" className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,13.5rem),1fr))] gap-4 max-sm:grid-cols-2 max-sm:gap-3">
              {standing?.phase === 'before' ? <>
                <SummaryCard icon={Users} label="Recebem o treinamento" note="Ninguém tem dia aberto ainda" value={people.toLocaleString('pt-BR')} />
                {nextOpens && <SummaryCard icon={CalendarClock} label="Primeiro dia" note={`Abre em ${dayAndMonth(nextOpens)}, à meia-noite`} value={dayAndMonth(nextOpens)} />}
              </> : standing ? <>
                <SummaryCard icon={PlayCircle} label="Participaram" note={`${percentOf(standing.started, people)}% de quem recebe`} value={standing.started.toLocaleString('pt-BR')} />
                {standing.phase === 'running' && <SummaryCard icon={CheckCircle2} label="Em dia" note="Fizeram todos os dias já abertos" value={standing.upToDate.size.toLocaleString('pt-BR')} />}
                <SummaryCard icon={TriangleAlert} label="Pendentes" note="Começaram e têm dia aberto para terminar"
                  onClick={standing.behind.size > 0 ? () => toggleFilter('group:behind') : undefined} pressed={filter?.key === 'group:behind'}
                  tone={standing.behind.size > 0 ? 'warning' : undefined} value={standing.behind.size.toLocaleString('pt-BR')} />
                <SummaryCard icon={standing.phase === 'running' ? CircleDashed : CheckCircle2} label="Concluíram"
                  note={standing.phase === 'running' && standing.days.at(-1)?.opensOn ? `O último dia abre em ${dayAndMonth(standing.days.at(-1)!.opensOn!)}` : `${percentOf(standing.completed, people)}% de quem recebe`}
                  value={standing.completed.toLocaleString('pt-BR')} />
              </> : <>
                <SummaryCard icon={PlayCircle} label="Participaram" note={`${percentOf(countOf('completed') + countOf('in-progress'), people)}% de quem recebe`}
                  value={(countOf('completed') + countOf('in-progress')).toLocaleString('pt-BR')} />
                <SummaryCard icon={CheckCircle2} label={training.current ? 'Concluíram' : 'Concluíram tudo'} note={`${percentOf(countOf('completed'), people)}% de quem recebe`}
                  value={countOf('completed').toLocaleString('pt-BR')} />
                <SummaryCard icon={CircleDashed} label="Não começaram" note="Ainda não assistiram nenhum vídeo" value={countOf('not-started').toLocaleString('pt-BR')} />
              </>}
            </section>
            {watched > 0 && <p className="-mt-1 m-0 flex flex-wrap items-baseline gap-x-1.5 text-sm text-muted-foreground">
              <span>Horas de treinamento</span>
              <strong className="font-semibold tabular-nums text-foreground">{formatDuration(watched)}</strong>
              {people > 0 && <><span aria-hidden="true">·</span><strong className="font-semibold tabular-nums text-foreground">{formatDuration(watched / people)}</strong><span>por pessoa</span></>}
            </p>}

            {standing && people > 0 && <section aria-label="Situação das pessoas e presença por dia" className={cn('grid gap-4', standing.phase !== 'before' && 'lg:grid-cols-2')}>
              {standing.phase !== 'before' && <Panel count={pluralize(people, 'pessoa', 'pessoas')} id="people-split-title" title="Como estão as pessoas">
                <PeopleSplit onSelect={toggleFilter} selected={filter?.key ?? null} standing={standing} />
              </Panel>}
              <Panel count={pluralize(standing.days.length, 'dia', 'dias')} id="day-presence-title" title="Presença por dia">
                <DayPresence days={standing.days} />
              </Panel>
            </section>}

            {/* only when someone is in a unit: a company with no unit in use has nothing to compare */}
            {standing?.phase !== 'before' && unitRows.some(row => row.unitId !== null) && <Panel count={pluralize(unitRows.filter(row => row.unitId !== null).length, 'unidade', 'unidades')} id="by-unit-title" title="Por unidade">
              <div className="overflow-x-auto">
                <table aria-labelledby="by-unit-title" className="m-0 w-full min-w-[34rem] border-collapse text-sm">
                  <thead>
                    <tr className="text-left text-xs font-semibold text-muted-foreground [&>th]:px-2 [&>th]:pb-2">
                      <th scope="col">Unidade</th>
                      {!unitScope.mine && <th scope="col">Coordenador</th>}
                      <th className="text-right" scope="col">Pessoas</th>
                      <th className="text-right" scope="col">{unitLabels.ok}</th>
                      <th className="text-right" scope="col">{standing ? 'Pendentes' : unitLabels.behind}</th>
                      <th className="text-right" scope="col">{unitLabels['not-started']}</th>
                      <th className="w-40" scope="col">{unitLabels.ok === 'Em dia' ? '% em dia' : '% concluído'}</th>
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
                      <td className="text-right tabular-nums">{row.ok}</td>
                      <td className={cn('text-right tabular-nums', row.behind > 0 && 'font-semibold text-warning')}>{row.behind}</td>
                      <td className="text-right tabular-nums">{row.notStarted}</td>
                      <td>
                        <div aria-label={`${row.okPercent}% ${unitLabels.ok === 'Em dia' ? 'em dia' : 'concluído'}`} aria-valuemax={100} aria-valuemin={0} aria-valuenow={row.okPercent} className="flex items-center gap-2" role="progressbar">
                          <span aria-hidden="true" className="h-1.5 flex-1 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${row.okPercent}%` }} /></span>
                          <strong className="w-10 text-right text-xs tabular-nums">{row.okPercent}%</strong>
                        </div>
                      </td>
                    </tr>)}
                  </tbody>
                </table>
              </div>
            </Panel>}

            <section aria-label="Progresso de todos os participantes" className="grid gap-4 lg:grid-cols-2">
              {data.participation.length === 0 ? (
                <Panel count="0 pessoas" id="where-they-are-title" title="Onde as pessoas estão">
                  <EmptyState description="Quando um treinamento for publicado, aparece aqui em que dia cada pessoa está." title="Nenhum dia entregue" />
                </Panel>
              ) : byTraining ? (
                <Panel count={pluralize(training.trainings.length, 'treinamento', 'treinamentos')} id="by-training-title" title="Andamento por treinamento">
                  <TrainingList audienceOf={audienceOf} onOpen={training.setSelectedId} participation={data.participation} trainings={training.trainings} />
                </Panel>
              ) : (
                <Panel count={pluralize(overview.participantCount, 'pessoa', 'pessoas')} id="where-they-are-title" title="Onde as pessoas estão">
                  <StepList key={training.selectedId} onSelect={chooseFilter} selected={filter?.key ?? null} steps={steps} />
                </Panel>
              )}

              <div className="grid min-w-0 content-start gap-4">
                <Panel count="Por data" id="completion-timeline-title" title="Ritmo de conclusão">
                  <CompletionTimeline participation={data.participation} />
                </Panel>
                <Panel count="Últimos 14 dias" id="recent-activity-title" title="Engajamento">
                  <RecentActivity participation={data.participation} />
                </Panel>
              </div>
            </section>

            <div className="grid min-w-0 scroll-mt-4" ref={peopleRef}>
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
                <>
                  {filter && <p className="m-0 flex flex-wrap items-center gap-3 rounded-md bg-muted px-3 py-2 text-sm" role="status">
                    <span className="inline-flex flex-wrap gap-1"><span>Mostrando só:</span><strong className="font-semibold">{filter.label}</strong></span>
                    <Button onClick={() => setFilterKey(null)} size="sm" variant="outline">Ver todos</Button>
                  </p>}
                  <ParticipantsTable certificates={certificatesByPerson} key={filter?.key ?? 'all'}
                    rows={filter ? data.rows.filter(row => filter.people.has(row.id)) : data.rows} />
                </>
              )}
            </Panel>
            </div>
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
function ParticipantsTable({ rows, certificates }: {
  rows: readonly ParticipantRow[];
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
              const count = rows.filter((row) => row.status === item).length;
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

// ── Engajamento: quem assistiu em cada um dos últimos 14 dias ───────────────

function RecentActivity({ participation }: { participation: readonly LearningParticipantProgress[] }) {
  const series = useMemo(() => activeParticipantsByDay(participation, 14), [participation]);
  const today = series.at(-1)?.count ?? 0;
  const week = useMemo(() => new Set(participation
    .filter((row) => row.lastAccessedAt && Date.now() - new Date(row.lastAccessedAt).getTime() < 7 * 86_400_000)
    .map((row) => row.participantId)).size, [participation]);

  return (
    <div className="grid gap-4">
      <div className="grid grid-cols-2 gap-4">
        <div className="grid gap-1">
          <strong className="text-4xl font-semibold tracking-tight tabular-nums">{today}</strong>
          <span className="text-sm text-muted-foreground">{today === 1 ? 'pessoa assistiu hoje' : 'pessoas assistiram hoje'}</span>
        </div>
        <div className="grid gap-1">
          <strong className="text-4xl font-semibold tracking-tight tabular-nums">{week}</strong>
          <span className="text-sm text-muted-foreground">nos últimos 7 dias</span>
        </div>
      </div>
      <ColumnChart
        ariaLabel={`Pessoas que assistiram por dia, últimos 14 dias: ${series.map((point) => `${dateLabel(point.date, { day: '2-digit', month: '2-digit' })} ${point.count}`).join(', ')}`}
        color={ACTIVITY_COLOR}
        height="h-28"
        points={columnPoints(series)}
        unit={(count) => `${count} ${count === 1 ? 'pessoa assistiu' : 'pessoas assistiram'}`}
      />
      {/* the report keeps each person's last access, not every visit: a day already past loses who came back later */}
      <small className="text-xs text-muted-foreground">Cada pessoa conta no último dia em que assistiu.</small>
    </div>
  );
}

// ── Como estão as pessoas: em dia, com dia pendente, não começaram ──────────

function PeopleSplit({ standing, selected, onSelect }: { standing: Standing; selected: string | null; onSelect: (key: string) => void }) {
  const labels = groupLabels(standing);
  const parts = groupOrder.map(group => ({ group, key: `group:${group}`, label: labels[group], count: peopleOf(standing, group).size, color: groupColors[group] }));
  return (
    <div className="grid gap-4">
      <span aria-hidden="true" className="flex h-3 gap-0.5 overflow-hidden rounded-full bg-muted">
        {parts.filter(part => part.count > 0).map(part => <span className="h-full first:rounded-l-full last:rounded-r-full" key={part.key}
          style={{ width: `${(part.count / standing.people) * 100}%`, backgroundColor: part.color }} />)}
      </span>
      <ul aria-label="Pessoas por situação" className="-mx-2 my-0 grid list-none gap-1 p-0">
        {parts.map(part => (
          <li key={part.key}>
            <button aria-pressed={selected === part.key}
              className={cn('m-0 flex w-full cursor-pointer items-center gap-2.5 rounded-md border-0 bg-transparent px-2 py-2 text-left text-sm text-foreground hover:bg-muted/60 disabled:cursor-default disabled:hover:bg-transparent', selected === part.key && 'bg-muted')}
              disabled={part.count === 0} onClick={() => onSelect(part.key)} type="button">
              <span aria-hidden="true" className="size-2.5 shrink-0 rounded-full" style={{ backgroundColor: part.color }} />
              <span className="min-w-0 flex-1">{part.label}</span>
              <strong className="font-semibold tabular-nums">{part.count.toLocaleString('pt-BR')}</strong>
              <span className="w-10 text-right text-xs tabular-nums text-muted-foreground">{`${percentOf(part.count, standing.people)}%`}</span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}

// ── Presença por dia: quem fez cada dia ─────────────────────────────────────

function DayPresence({ days }: { days: readonly DayStanding[] }) {
  return (
    <div className="grid gap-3">
      <ul aria-label="Presença em cada dia" className="m-0 grid list-none gap-3 p-0">
        {days.map(day => (
          <li className="grid gap-1.5" key={day.key}>
            <span className="flex flex-wrap items-baseline justify-between gap-x-3 text-sm">
              <span className="min-w-0 break-words">
                <span className="font-semibold">{day.name}</span>
                {day.title && <span className="text-muted-foreground">{` · ${day.title}`}</span>}
              </span>
              {day.closed
                ? <span className="inline-flex items-center gap-1 text-xs text-muted-foreground"><Lock aria-hidden="true" className="size-3" />{`Abre em ${dayAndMonth(day.opensOn!)}`}</span>
                : <span className="text-xs tabular-nums text-muted-foreground">{`${day.done.toLocaleString('pt-BR')} de ${day.people.toLocaleString('pt-BR')} · ${percentOf(day.done, day.people)}%`}</span>}
            </span>
            <span aria-hidden="true" className="flex h-2 gap-0.5 overflow-hidden rounded-full bg-muted">
              {!day.closed && day.done > 0 && <span className="h-full rounded-full" style={{ width: `${(day.done / day.people) * 100}%`, backgroundColor: statusColors.completed }} />}
              {!day.closed && day.started > 0 && <span className="h-full rounded-full" style={{ width: `${(day.started / day.people) * 100}%`, backgroundColor: statusColors['in-progress'] }} />}
            </span>
          </li>
        ))}
      </ul>
      <p className="m-0 flex flex-wrap gap-x-4 gap-y-1 text-xs text-muted-foreground">
        <span className="inline-flex items-center gap-1.5"><span aria-hidden="true" className="size-2 rounded-full" style={{ backgroundColor: statusColors.completed }} />Concluíram o dia</span>
        <span className="inline-flex items-center gap-1.5"><span aria-hidden="true" className="size-2 rounded-full" style={{ backgroundColor: statusColors['in-progress'] }} />Começaram</span>
      </p>
    </div>
  );
}

function SummaryCard({ icon: Icon, label, value, note, tone, pressed, onClick }: {
  icon: LucideIcon; label: string; value: string; note?: string;
  /** warning: something to act on; with `onClick`, the card shows who it is in the list below. */
  tone?: 'warning'; pressed?: boolean; onClick?: () => void;
}) {
  const body = (
    <>
      <span className="flex items-center justify-between gap-3">
        <span className={cn('text-[0.8125rem] font-medium', tone === 'warning' ? 'text-warning' : 'text-muted-foreground')}>{label}</span>
        <span aria-hidden="true" className={cn('grid size-8 place-items-center rounded-full', tone === 'warning' ? 'bg-card text-warning' : 'bg-muted text-foreground')}><Icon className="size-4" /></span>
      </span>
      <strong className="text-3xl font-semibold tracking-tight tabular-nums">{value}</strong>
      {note && <small className="text-xs text-muted-foreground">{note}</small>}
      {onClick && <span className="text-xs font-semibold text-warning underline-offset-2 group-hover:underline">{pressed ? 'Mostrando na lista' : 'Ver quem são'}</span>}
    </>
  );
  const card = cn('grid min-w-0 content-start gap-2 rounded-xl px-5 py-4 shadow-card max-sm:px-4', tone === 'warning' ? 'bg-warning-soft' : 'bg-card');
  if (!onClick) return <article className={card}>{body}</article>;
  return (
    <button aria-pressed={pressed} className={cn(card, 'group m-0 w-full cursor-pointer border-0 text-left font-[inherit] text-foreground hover:ring-2 hover:ring-warning/30 aria-pressed:ring-2 aria-pressed:ring-warning/60')}
      onClick={onClick} type="button">
      {body}
    </button>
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
