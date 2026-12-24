import { saveFile } from '@/lib/saveFile';
import { ArrowLeft } from 'lucide-react';
import { lazy, Suspense, useMemo, useState } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom';
import type { PlatformCourse } from '@/api';
import { Button, buttonVariants } from '@/components/ui/button';
import { EmptyState, Page } from '@/components/ui/page';
import { courseLessons as titlesOf } from '@/courseEditor/courseTrack';
import { cn } from '@/lib/utils';
import LoadingState from '@/LoadingState';
import { isLocked } from '@/plans/offers';
import { usePlan } from '@/plans/PlanContext';
import AudiencePicker from '@/trainings/AudiencePicker';
import AudienceRow from '@/trainings/AudienceRow';
import PublishDialog from '@/trainings/PublishDialog';
import { partWord } from '@/trainings/partWord';
import { periodLabel } from '@/trainings/trainingFormat';
import { useUnitScope } from '@/trainings/unitScope';
import BuilderGrid from './BuilderGrid';
import BuilderMessages from './BuilderMessages';
import BuilderSetup from './BuilderSetup';
import BuilderToasts from './BuilderToasts';
import CopyDialog from './CopyDialog';
import EndTrainingDialog from './EndTrainingDialog';
import { Hero } from '@/components/ui/hero';
import HeroActions from './HeroActions';
import HeroSummary from './HeroSummary';
import LeaveDialog from './LeaveDialog';
import TrainingDates from './TrainingDates';
import UseReadyDialog from './UseReadyDialog';
import { datesOf, totalsOf } from './builderDays';
import { findIssues } from './builderIssues';
import { builderMode } from './builderMode';
import { planToCsv } from './csv';
import { phaseGroup, phaseLabel, preparing as inPreparation, sipatPhase } from './sipatPhase';
import { useAutoSave } from './useAutoSave';
import { useBoardEdits } from './useBoardEdits';
import { useBuilderContent } from './useBuilderContent';
import { useBuilderLoad } from './useBuilderLoad';
import { useBuilderSave } from './useBuilderSave';
import { useBuilderState } from './useBuilderState';
import { useCopyTraining } from './useCopyTraining';
import { useDayUploads, type PreparingVideo } from './useDayUploads';
import { useExpiring } from './useExpiring';
import { reloadForNewVersion } from '@/lib/newVersion';
import { useLeaveGuard } from './useLeaveGuard';
import { useNewAudience } from './useNewAudience';
import { useRename } from './useRename';
import { useTaste } from './useTaste';
import { useTrainingActions } from './useTrainingActions';
// the participant's look (its player and styles) comes only when someone opens the preview
const TrainingPreview = lazy(() => import('./preview/TrainingPreview').catch(reloadForNewVersion));

function download(name: string, text: string) {
  saveFile(new Blob([text], { type: 'text/csv;charset=utf-8' }), name);
}

/**
 * One SIPAT of a company: a week of training. It is built as a draft (start date, days, a theme for each day),
 * can start from another SIPAT, and goes live when published. The company's administrator and the operator use it alike,
 * except on Bronze: there only the operator builds, and the company sees the grid, of its trainings and of the ready ones.
 * A coordinator builds what is only of their units, the same way; the company's that also reaches them opens to be seen.
 */
export default function SipatBuilderPage({ basePath, canEditThemes = false, template = false }: {
  basePath: string; canEditThemes?: boolean;
  /** A template of the operation (the route's `courseId`): the same board, of no company, so without dates, audience, link or publishing. */
  template?: boolean;
}) {
  const navigate = useNavigate();
  const params = useParams();
  const [search, setSearch] = useSearchParams();
  const unitScope = useUnitScope();
  const { ask, capabilities: portalCapabilities, readOnly, explain } = usePlan();
  const isNew = !template && params.sipatId === 'nova';
  const templateId = template ? params.courseId ?? '' : '';
  const state = useBuilderState(isNew);
  const {
    sipat, missing, loading, error, notice, setNotice, stage, name, setName, dayCount, setDayCount, startDate, setStartDate, days, dirty, setDirty,
    autoSave, naming, limit, setLimit, opensByDay, setOpensByDay, busy, doing, undelivered, setUndelivered, removed, setRemoved, showIssues, setShowIssues,
    templateCourse, others, plans,
  } = state;
  const capabilities = portalCapabilities ?? state.capabilities;
  const mode = builderMode({ template, canEditThemes, isNew, capabilities, demonstration: search.get('montar') === '1', sipat, plans });
  const { company, held, tasting, fixed, watched, cancelled, published } = mode;
  const taste = (on: boolean) => setSearch(current => {
    const next = new URLSearchParams(current);
    if (on) next.set('montar', '1'); else next.delete('montar');
    return next;
  }, { replace: true });
  const { asks: asksAudience, startsFor, audience, setAudience, registry: audienceRegistry, setRegistry: setAudienceRegistry, createTraining } = useNewAudience({ isNew, held, unitScope, setError: state.setError });

  // videos sent from a day, already with the company, waiting to be prepared: they come onto that day when ready
  const [preparing, setPreparing] = useState<PreparingVideo[]>([]);
  const { catalog, trainings, fetchContent, applyContent, refreshContent } = useBuilderContent({ template, canEditThemes, courseId: params.courseId, preparing: preparing.length > 0 });
  const load = useBuilderLoad(state, { isNew, sipatId: params.sipatId, template, templateId, fetchContent, applyContent });
  const [leavingTo, setLeavingTo] = useLeaveGuard(dirty || undelivered, naming);
  // success notices float at the bottom of the screen, where they are seen however the grid is scrolled, and leave on their own
  useExpiring(notice, () => setNotice(''), 6000);
  useExpiring(removed, () => setRemoved(null), 8000);
  const { arriving, sendToDay } = useDayUploads(state, { catalog, refreshContent, preparing, setPreparing, ownUnitOnly: unitScope.mine });

  const [training, setTraining] = useState('');
  const [copying, setCopying] = useState(false);
  const [confirmingLaunch, setConfirmingLaunch] = useState(false);
  const [confirmingEnd, setConfirmingEnd] = useState(false);
  // saying when the ready training on screen starts
  const [using, setUsing] = useState(false);
  // the training the way the participant sees it, from what is on the board now
  const [previewing, setPreviewing] = useState(false);

  const totals = useMemo(() => totalsOf(days, catalog), [days, catalog]);
  const { firstDate, lastDate, shownLimit } = datesOf(days, limit);
  const issues = useMemo(() => findIssues(name, days, opensByDay), [name, days, opensByDay]);
  const issueCount = Object.keys(issues.days).length + (issues.name ? 1 : 0);

  /** Marks what is missing on the day itself and brings the first one into view. Returns true when nothing is missing. */
  function checkIssues(): boolean {
    if (issueCount === 0) return true;
    setShowIssues(true); setNotice('');
    requestAnimationFrame(() => document.querySelector('[data-day-issue], [data-name-issue]')
      ?.scrollIntoView?.({ behavior: 'smooth', block: 'nearest', inline: 'center' }));
    return false;
  }

  const { touch, edit, start, fromTemplate, moveStart, removeDay, undoRemove } = useBoardEdits(state, { tasting, catalog, trainings, firstDate });
  // a training of the operation, open to be seen before the company uses it
  const readyId = held && isNew ? search.get('pronto') : null;
  const { ready, adrift, looking, leaveTaste } = useTaste(state, { readyId, isNew, fixed, tasting, basePath, taste, load });
  const { save, store, publish } = useBuilderSave(state, { isNew, template, templateId, held, published, basePath, firstDate, lastDate, issueCount, checkIssues, createTraining, ask });
  const canAutoSave = useAutoSave(state, { isNew, template, held, basePath, firstDate, lastDate, createTraining });
  const rename = useRename(state, { tasting, template, templateId, touch });
  const { coverPicker, changeCover, makeMine, share, end, editWeek } = useTrainingActions(state, { basePath, canEditThemes, template, templateId, held, fixed, unitScope, save, store, taste, ask });
  const copyTraining = useCopyTraining(state, { isNew, basePath, createTraining });

  function copyFromTemplate(source: PlatformCourse) {
    if (!catalog) return;
    setCopying(false);
    if (fixed) { ask('duplicate'); return; }
    fromTemplate(source);
  }

  async function copyFrom(sourceId: string) {
    setCopying(false);
    if (held) { ask('duplicate'); return; }
    await copyTraining(sourceId);
  }

  if (loading || adrift || looking) return <LoadingState>Carregando o treinamento...</LoadingState>;
  if (!catalog) {
    return <Page><div className="grid justify-items-start gap-3">
      <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error || 'Não foi possível carregar o catálogo.'}</p>
      <Button onClick={() => void load()} variant="outline">Tentar novamente</Button>
    </div></Page>;
  }

  if (missing) {
    return <Page><EmptyState action={<Link className={buttonVariants()} to={basePath}>Ver os treinamentos</Link>}
      description={unitScope.mine ? 'Ele não existe mais, ou é de outra unidade.' : 'Ele não existe mais, ou o endereço está incompleto.'} title="Não encontrei este treinamento" /></Page>;
  }

  if (readyId && !ready) {
    return <Page><EmptyState action={<Link className={buttonVariants()} to={basePath}>Ver os treinamentos</Link>}
      description="Ele saiu da lista de treinamentos prontos da sua empresa. Escolha outro." title="Este treinamento pronto não está mais disponível" /></Page>;
  }

  // the operation builds for any company; on Bronze (sipatonline.com.br/plans.html) the company only sees what it built
  const canCustomizeGrid = canEditThemes || tasting || capabilities?.customizeGrid !== false;
  const emptyDraft = fixed && !days.some(day => day.videos.some(Boolean));
  const sources = others.filter(item => item.id !== sipat?.id && (plans.find(plan => plan.sipatEventId === item.id)?.days ?? 0) > 0);
  // the operation's templates to start from, beside the company's own trainings
  const templateSources = trainings.filter(item => titlesOf(item).length > 0);
  const canCopy = sources.length > 0 || templateSources.length > 0;
  const phase = sipat ? sipatPhase(sipat, days.filter(day => day.videos.some(Boolean)).length) : null;
  const label = phase && (held && phaseGroup(phase) === 'draft' ? inPreparation : phaseLabel[phase]);
  // the name is edited in the title itself, whatever the training's status
  const canRename = tasting || (!held && !watched && stage === 'grid' && (!template || templateCourse !== null));
  const exportCsv = () => download(`${(name || 'sipat').trim().toLowerCase().replace(/[^a-z0-9]+/gi, '-')}.csv`, planToCsv(days, catalog));

  return <Page className={cn('builder-page min-[761px]:-mb-6 short:-mt-5 short:-mb-9 short:gap-2.5', stage === 'grid' && 'min-[761px]:flex min-[761px]:min-h-[calc(100dvh-3.5rem)] min-[761px]:flex-col short:min-h-[calc(100dvh-1.5rem)]')}>
    <Hero className="short:gap-y-1 short:py-2 max-[760px]:gap-4 max-[760px]:px-4 max-[760px]:pt-3 max-[760px]:pb-4">
      {/* two rows on the computer, so the days start high on a notebook: where it is and what is done with it, then its name and its dates */}
      <div className="flex w-full flex-wrap items-center justify-between gap-x-6 gap-y-2 max-[760px]:contents">
        <div className="flex min-w-0 flex-wrap items-center gap-x-5 gap-y-1 max-[760px]:w-full">
          <Link className="group m-0 inline-flex flex-none items-center gap-[0.4rem] text-[0.875rem] font-semibold text-ink-soft no-underline hover:text-forest max-[760px]:min-h-11" to={basePath}><ArrowLeft aria-hidden="true" className="size-4 transition-transform duration-200 ease-[ease] group-hover:-translate-x-[3px]" /> Todos os treinamentos</Link>
          {/* who it is for: the whole company, or the units and sectors marked */}
          {stage === 'grid' && sipat && !cancelled && <AudienceRow canEdit={!watched} company={watched} onLocked={held && !watched ? () => ask('audience') : undefined} openAtStart={search.get('para-quem') === '1'} sipatId={sipat.id} whole={!unitScope.mine} />}
        </div>
        {stage === 'grid' && <HeroActions ask={ask} busy={busy} canCopy={canCopy} dirty={dirty} doing={doing} emptyDraft={emptyDraft} explain={explain} hasSipat={!!sipat} mode={mode}
          noDays={days.length === 0} onCopy={() => setCopying(true)} onCover={() => coverPicker.current?.click()} onEdit={() => void editWeek()} onEnd={() => setConfirmingEnd(true)}
          onExport={exportCsv} onMakeMine={() => void makeMine()} onPreview={() => setPreviewing(true)} onPublish={() => { if (checkIssues()) setConfirmingLaunch(true); }}
          onSave={() => void store()} onShare={() => void share()} onUse={() => setUsing(true)} readOnly={readOnly} ready={!!ready} units={unitScope.units.length} />}
      </div>
      <div className="flex w-full flex-wrap items-center justify-between gap-x-6 gap-y-3 short:gap-x-2">
      <HeroSummary ask={ask} autoSave={autoSave} canAutoSave={canAutoSave} canRename={canRename} capabilities={capabilities} days={days.length} dirty={dirty} label={label} mode={mode}
        name={name} nameMissing={showIssues && !!issues.name} onRename={rename} ready={!!ready} stage={stage} totals={totals} undelivered={undelivered} />
      {stage === 'grid' && <TrainingDates busy={busy} days={days} editable={!fixed && !watched} firstDate={firstDate} lastDate={lastDate} limit={shownLimit}
        onChangeLocked={watched ? undefined : () => ask('stage')} onLimit={value => { setLimit(value); touch(); }} onOpensByDay={value => { setOpensByDay(value); touch(); setNotice(''); }}
        onStart={moveStart} opensByDay={opensByDay} period={sipat && firstDate ? periodLabel(sipat.startsAt, sipat.endsAt) : null} />}
      </div>
    </Hero>

    <input accept="image/png,image/jpeg,image/webp" aria-label="Capa do treinamento" className="sr-only" onChange={event => { const file = event.target.files?.[0]; event.target.value = ''; if (file) void changeCover(file); }} ref={coverPicker} tabIndex={-1} type="file" />
    <BuilderMessages basePath={basePath} emptyDraft={emptyDraft} error={error} issues={showIssues && issueCount > 0 && stage === 'grid' ? issues : null} mode={mode}
      noSubjects={catalog.subjects.length === 0} onLeaveTaste={leaveTaste} />

    {stage === 'setup'
      ? <BuilderSetup
        audience={asksAudience && (audienceRegistry
          ? <AudiencePicker canCreate={!unitScope.mine} key={startsFor ?? 'none'} onChange={setAudience} onRegistryChanged={setAudienceRegistry} registry={audienceRegistry} value={startsFor ? [{ unitId: startsFor, sectorId: null }] : null} whole={!unitScope.mine} />
          : <p className="m-0 text-sm text-muted-foreground">Carregando as unidades...</p>)}
        audienceSaid={!asksAudience || audience !== null}
        dayCount={dayCount} name={name} onDayCount={setDayCount} limit={limit} onLimit={setLimit} onName={setName} onStart={() => start(training)}
        onStartDate={setStartDate} startDate={startDate}
        onOpensByDay={setOpensByDay} opensByDay={opensByDay}
        onCopy={canCopy ? () => setCopying(true) : undefined}
        // what it starts from says how its days open; it can be changed right below
        onTraining={id => { setTraining(id); const source = trainings.find(item => item.id === id); if (source) setOpensByDay(source.opensByDay === true); }} training={training}
        trainings={trainings.map(item => ({ id: item.id, title: item.title, titles: titlesOf(item).length }))} />
      : !emptyDraft && <BuilderGrid held={fixed && !watched} undated={fixed && !!ready} onBuild={() => taste(true)} lacks={company && !watched ? { videos: isLocked(capabilities, 'videos'), games: isLocked(capabilities, 'games') } : undefined} locked={fixed || watched} readOnly={watched}
        onLocked={company && !watched ? ask : undefined} canCustomizeGrid={canCustomizeGrid} canEditThemes={canEditThemes} catalog={catalog} days={days} issues={showIssues ? issues.days : undefined}
        onChange={edit} onRemoveDay={removeDay} opensByDay={opensByDay}
        onMore={() => void editWeek()} moreDisabled={busy || days.length === 0}
        onEdit={watched ? undefined : () => { if (!busy) void editWeek(); }}
        // every day has its own "Enviar vídeo", for a company that has its own videos (Diamante)
        arriving={arriving} onSendToDay={capabilities?.internalVideos && !watched ? (dayKey, files) => void sendToDay(dayKey, files) : undefined}
        // a game edited or duplicated from the board: its name and texts come again with the catalog
        onGamesChanged={async message => { await refreshContent(); setNotice(message); }}
        template={template} drawsOf={template || watched ? undefined : sipat?.id} />}

    {copying && <CopyDialog onClose={() => setCopying(false)} onCopy={id => void copyFrom(id)} onTemplate={copyFromTemplate} plans={plans} sources={sources} template={template} templateSources={templateSources} />}

    {(notice || removed) && <BuilderToasts days={days} notice={notice} onCloseNotice={() => setNotice('')} onCloseRemoved={() => setRemoved(null)} onUndo={undoRemove} removed={removed} />}

    {previewing && <Suspense fallback={<div className="fixed inset-0 z-50 grid place-items-center bg-[rgb(11_36_31/0.55)] animate-overlay-in"><LoadingState>Abrindo a prévia...</LoadingState></div>}>
      <TrainingPreview catalog={catalog} days={days} games={capabilities?.quizzes !== false} name={name} onClose={() => setPreviewing(false)} opensByDay={opensByDay} word={partWord(days.map(day => day.date))} />
    </Suspense>}

    {using && ready && <UseReadyDialog onClose={() => setUsing(false)} ready={ready}
      onTaken={id => { setUsing(false); setNotice('Treinamento publicado: ele já está com os participantes da sua empresa.'); navigate(`${basePath}/${id}`, { replace: true }); }} />}

    {confirmingEnd && sipat && <EndTrainingDialog onClose={() => setConfirmingEnd(false)} onEnd={() => { setConfirmingEnd(false); void end(); }} title={sipat.title} />}

    {leavingTo && <LeaveDialog busy={busy} dirty={dirty} onDiscard={() => { const to = leavingTo; setDirty(false); setUndelivered(false); setLeavingTo(null); navigate(to); }}
      onSave={() => { const to = leavingTo; setLeavingTo(null); void store().then(done => { if (done?.delivered) navigate(to); }); }} onStay={() => setLeavingTo(null)} published={published} />}

    {/* only a draft is published from here: a published one is saved and updated by its own button */}
    {confirmingLaunch && <PublishDialog onClose={() => setConfirmingLaunch(false)} onPublish={() => { setConfirmingLaunch(false); void publish(); }} opensByDay={opensByDay}
      sipatId={sipat?.id} targets={sipat ? undefined : audience ?? []} title={name.trim()} />}
  </Page>;
}
