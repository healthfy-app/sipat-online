import { FileSpreadsheet } from 'lucide-react';
import { useEffect, useMemo, useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import type { CompanyCertificate, LearningParticipantProgress } from './api';
import {
  receiving,
  summarizeCompanyProgress,
  summarizeParticipants,
  type CompanyLearningOverview,
} from './participantProgress';
import {
  formatDuration,
  toParticipantRows,
  type ParticipantRow,
} from './dashboard/companyDashboardData';
import { Button, buttonVariants } from '@/components/ui/button';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { cn } from '@/lib/utils';
import UnplacedNotice from './collaborators/UnplacedNotice';
import FirstCoordinationCard from './coordination/FirstCoordinationCard';
import { totalWatchedMilliseconds } from './dashboard/activity';
import { byUnit, type UnitGroup } from './dashboard/byUnit';
import CompletionTimeline from './dashboard/CompletionTimeline';
import DashboardPanel from './dashboard/DashboardPanel';
import { pluralize } from './dashboard/dashboardText';
import DayPresence from './dashboard/DayPresence';
import IndicatorCards from './dashboard/IndicatorCards';
import { ParticipantsTable } from './dashboard/ParticipantsTable';
import PeopleSplit from './dashboard/PeopleSplit';
import RecentActivity from './dashboard/RecentActivity';
import { StepList, TrainingList } from './dashboard/StepPanels';
import UnitBoard from './dashboard/UnitBoard';
import { groupLabels, peopleOf } from './dashboard/unitGroups';
import { useCompanyOverview } from './dashboard/useCompanyOverview';
import { standingOf } from './dashboard/whereAreThey';
import { dayAndMonth } from './trainings/dayOpening';
import DrawBanner from './draws/DrawBanner';
import { useDrawMoment } from './draws/useDrawMoment';
import LoadingState from './LoadingState';
import PlanStrip from './plans/PlanStrip';
import { TrainingSelect } from './trainings/TrainingSelect';
import { inPlace, unplacedName, useUnitScope } from './trainings/unitScope';
import { forWhom, useAudiences } from './trainings/useAudiences';
import { filterByTraining, useTrainingFilter } from './trainings/useTrainingFilter';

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
  // with a unit chosen at the top, every number is about its people (where each one is comes apart: without it, the whole company)
  const unitScope = useUnitScope();
  const { place } = unitScope;
  const { loaded, profiles, registry, certificates, placement, coordinators, isLoading, error, setError, refresh, placedPeople } = useCompanyOverview(place);
  const training = useTrainingFilter(loaded?.participation ?? noRows);
  const audiences = useAudiences();
  const navigate = useNavigate();
  const [notice, setNotice] = useState('');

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
  const { moment: draw } = useDrawMoment();
  // how each unit that receives it is doing, while the whole company is on screen; a unit put away is still where its people are
  const unitRows = useMemo(() => {
    if (!data || !profiles || !unitScope.active || place !== null) return [];
    const groupOf = standing
      ? (row: ParticipantRow): UnitGroup => (standing.upToDate.has(row.id) ? 'ok' : standing.notStarted.has(row.id) ? 'not-started' : 'behind')
      : (row: ParticipantRow): UnitGroup => (row.status === 'completed' ? 'ok' : row.status === 'in-progress' ? 'behind' : 'not-started');
    return byUnit(data.rows, profiles, registry?.units ?? unitScope.units, groupOf);
  }, [data, profiles, unitScope.active, place, unitScope.units, registry, standing]);
  const [exportState, setExportState] = useState<{ busy: boolean; message: string }>({ busy: false, message: '' });

  const afterPlacing = async (message: string) => { setNotice(message); await placedPeople(); };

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
    standing?.phase === 'open' && standing.days.length > 1 ? 'Todos os dias abertos' : null,
    training.current || standing ? pluralize(people, 'pessoa recebe', 'pessoas recebem') : pluralize(people, 'pessoa recebe algum treinamento', 'pessoas recebem algum treinamento'),
    data.outside > 0 ? pluralize(data.outside, 'com acesso não recebe', 'com acesso não recebem') : people > 0 ? 'Todos os que têm acesso recebem' : null,
    watched > 0 ? `${formatDuration(watched)} assistidos` : null,
  ].filter((part): part is string => !!part) : [];
  const unitLabels = standing ? groupLabels(standing) : { ok: 'Concluíram', behind: 'Em andamento', 'not-started': 'Não começaram' };

  return (
    <div className="page-content">
      <Page>
        <PageHeader
          actions={(
            <>
              <Button disabled={isLoading} onClick={() => void refresh()} variant="outline">Atualizar</Button>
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
        <DrawBanner moment={draw} part="card" />
        {/* the training on screen in one line: which, for whom, where it is today, and the draw's mark */}
        <TrainingSelect audience={audience} onChange={training.setSelectedId} trainings={training.trainings} value={training.selectedId}>
          {!isLoading && strip.length > 0 && <p className="m-0 flex min-h-9 flex-wrap items-center gap-x-2 gap-y-1 text-sm text-muted-foreground">
            {strip.map((part, index) => <span className="inline-flex items-center gap-2" key={part}>
              {index > 0 && <span aria-hidden="true">·</span>}
              <span className={index === 0 && unitScope.unit ? 'font-semibold text-foreground' : undefined}>{part}</span>
            </span>)}
            {(draw?.kind === 'soon' || draw?.kind === 'published') && <><span aria-hidden="true">·</span><DrawBanner moment={draw} part="note" /></>}
          </p>}
        </TrainingSelect>

        {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
        {exportState.message && (
          <p aria-live="polite" className="m-0 text-sm text-muted-foreground" role="status">{exportState.message}</p>
        )}
        {error && (
          <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
            <p className="m-0 text-sm font-medium text-destructive">{error}</p>
            <Button onClick={() => void refresh()} size="sm" variant="outline">Tentar novamente</Button>
          </div>
        )}

        {personId && <FirstCoordinationCard personId={personId} />}
        <UnplacedNotice onPlaced={afterPlacing} onSee={() => navigate('/admin/learning')} />
        <PlanStrip />

        {isLoading ? (
          <LoadingState className="list-state">Carregando o progresso...</LoadingState>
        ) : data && overview && (
          <>
            <IndicatorCards countOf={countOf} oneTraining={!!training.current} onPending={() => toggleFilter('group:behind')}
              pendingPressed={filter?.key === 'group:behind'} people={people} standing={standing} />

            {standing && people > 0 && <section aria-label="Situação das pessoas e presença por dia" className={cn('grid gap-4', standing.phase !== 'before' && 'lg:grid-cols-2')}>
              {standing.phase !== 'before' && <DashboardPanel count={pluralize(people, 'pessoa', 'pessoas')} id="people-split-title" title="Como estão as pessoas">
                <PeopleSplit onSelect={toggleFilter} selected={filter?.key ?? null} standing={standing} />
              </DashboardPanel>}
              <DashboardPanel count={pluralize(standing.days.length, 'dia', 'dias')} id="day-presence-title" title="Presença por dia">
                <DayPresence days={standing.days} />
              </DashboardPanel>
            </section>}

            {/* only when someone is in a unit: a company with no unit in use has nothing to compare */}
            {standing?.phase !== 'before' && unitRows.some(row => row.unitId !== null) && <UnitBoard coordinators={coordinators} labels={unitLabels} onError={setError}
              onPlaced={afterPlacing} pendingColumn={standing ? 'Pendentes' : unitLabels.behind} unitRows={unitRows} />}

            <section aria-label="Progresso de todos os participantes" className="grid gap-4 lg:grid-cols-2">
              {data.participation.length === 0 ? (
                <DashboardPanel count="0 pessoas" id="where-they-are-title" title="Onde as pessoas estão">
                  <EmptyState description="Quando um treinamento for publicado, aparece aqui em que dia cada pessoa está." title="Nenhum dia entregue" />
                </DashboardPanel>
              ) : byTraining ? (
                <DashboardPanel count={pluralize(training.trainings.length, 'treinamento', 'treinamentos')} id="by-training-title" title="Andamento por treinamento">
                  <TrainingList audienceOf={audienceOf} onOpen={training.setSelectedId} participation={data.participation} trainings={training.trainings} />
                </DashboardPanel>
              ) : (
                <DashboardPanel count={pluralize(overview.participantCount, 'pessoa', 'pessoas')} id="where-they-are-title" title="Onde as pessoas estão">
                  <StepList key={training.selectedId} onSelect={chooseFilter} selected={filter?.key ?? null} steps={steps} />
                </DashboardPanel>
              )}

              <div className="grid min-w-0 content-start gap-4">
                <DashboardPanel count="Por data" id="completion-timeline-title" title="Ritmo de conclusão">
                  <CompletionTimeline participation={data.participation} />
                </DashboardPanel>
                <DashboardPanel count="Últimos 14 dias" id="recent-activity-title" title="Engajamento">
                  <RecentActivity participation={data.participation} />
                </DashboardPanel>
              </div>
            </section>

            <div className="grid min-w-0 scroll-mt-4" ref={peopleRef}>
            <DashboardPanel count={pluralize(overview.participantCount, 'colaborador', 'colaboradores')} id="company-participants-title" title={unitScope.mine ? 'Colaboradores' : `Colaboradores da ${companyName}`}>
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
            </DashboardPanel>
            </div>
          </>
        )}
      </Page>
    </div>
  );
}
