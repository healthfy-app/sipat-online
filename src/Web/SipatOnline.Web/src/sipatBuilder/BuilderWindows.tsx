import { lazy, Suspense } from 'react';
import LoadingState from '@/components/LoadingState';
import { reloadForNewVersion } from '@/lib/newVersion';
import PublishDialog from '@/trainings/PublishDialog';
import { partWord } from '@/trainings/partWord';
import BuilderToasts from './BuilderToasts';
import CopyDialog from './list/CopyDialog';
import EndTrainingDialog from './list/EndTrainingDialog';
import LeaveDialog from './LeaveDialog';
import UseReadyDialog from './list/UseReadyDialog';
import type { BuilderFacts } from './builderFacts';
import type { Catalog } from './model';
import type { SipatBuilder } from './useSipatBuilder';
// the participant's look (its player and styles) comes only when someone opens the preview
const TrainingPreview = lazy(() => import('./preview/TrainingPreview').catch(reloadForNewVersion));

/** What opens over the board: copying, the notices, the preview, and the questions before an action. */
export default function BuilderWindows({ builder, facts, catalog }: { builder: SipatBuilder; facts: BuilderFacts; catalog: Catalog }) {
  const { basePath, template, navigate, state, capabilities, ready, edits, actions, mode, newAudience, store, publish, copying, setCopying, copyFrom,
    copyFromTemplate, previewing, setPreviewing, using, setUsing, confirmingEnd, setConfirmingEnd, confirmingLaunch, setConfirmingLaunch, leavingTo, setLeavingTo } = builder;
  const { sipat, days, plans, notice, setNotice, removed, setRemoved, name, opensByDay, busy, dirty, setDirty, setUndelivered } = state;

  return <>
    {copying && <CopyDialog onClose={() => setCopying(false)} onCopy={id => void copyFrom(id)} onTemplate={copyFromTemplate} plans={plans} sources={facts.sources} template={template} templateSources={facts.templateSources} />}

    {(notice || removed) && <BuilderToasts days={days} notice={notice} onCloseNotice={() => setNotice('')} onCloseRemoved={() => setRemoved(null)} onUndo={edits.undoRemove} removed={removed} />}

    {previewing && <Suspense fallback={<div className="fixed inset-0 z-50 grid place-items-center bg-forest-deep/55 animate-overlay-in"><LoadingState>Abrindo a prévia...</LoadingState></div>}>
      <TrainingPreview catalog={catalog} days={days} games={capabilities?.quizzes !== false} name={name} onClose={() => setPreviewing(false)} opensByDay={opensByDay} word={partWord(days.map(day => day.date))} />
    </Suspense>}

    {using && ready && <UseReadyDialog onClose={() => setUsing(false)} ready={ready}
      onTaken={id => { setUsing(false); setNotice('Treinamento publicado: ele já está com os participantes da sua empresa.'); navigate(`${basePath}/${id}`, { replace: true }); }} />}

    {confirmingEnd && sipat && <EndTrainingDialog onClose={() => setConfirmingEnd(false)} onEnd={() => { setConfirmingEnd(false); void actions.end(); }} title={sipat.title} />}

    {leavingTo && <LeaveDialog busy={busy} dirty={dirty} onDiscard={() => { const to = leavingTo; setDirty(false); setUndelivered(false); setLeavingTo(null); navigate(to); }}
      onSave={() => { const to = leavingTo; setLeavingTo(null); void store().then(done => { if (done?.delivered) navigate(to); }); }} onStay={() => setLeavingTo(null)} published={mode.published} />}

    {/* only a draft is published from here: a published one is saved and updated by its own button */}
    {confirmingLaunch && <PublishDialog onClose={() => setConfirmingLaunch(false)} onPublish={() => { setConfirmingLaunch(false); void publish(); }} opensByDay={opensByDay}
      sipatId={sipat?.id} targets={sipat ? undefined : newAudience.audience ?? []} title={name.trim()} />}
  </>;
}
