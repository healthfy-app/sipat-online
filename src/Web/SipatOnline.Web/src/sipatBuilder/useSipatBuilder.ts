import { useMemo, useState } from 'react';
import { useNavigate, useParams, useSearchParams } from 'react-router-dom';
import type { PlatformCourse } from '@/api';
import { usePlan } from '@/plans/PlanContext';
import { useUnitScope } from '@/trainings/audience/unitScope';
import { datesOf, totalsOf } from './builderDays';
import { findIssues } from './builderIssues';
import { builderMode } from './builderMode';
import { useAutoSave } from './useAutoSave';
import { useBoardEdits } from './board/useBoardEdits';
import { useBuilderContent } from './useBuilderContent';
import { useBuilderLoad } from './useBuilderLoad';
import { useBuilderSave } from './useBuilderSave';
import { useBuilderState } from './useBuilderState';
import { useCopyTraining } from './list/useCopyTraining';
import { useDayUploads, type PreparingVideo } from './day/useDayUploads';
import { useExpiring } from './useExpiring';
import { useLeaveGuard } from './useLeaveGuard';
import { useNewAudience } from './list/useNewAudience';
import { useRename } from './list/useRename';
import { useTaste } from './useTaste';
import { useTrainingActions } from './list/useTrainingActions';

/** Everything the board of one training knows and does, put together from its parts; the page only draws it. */
export function useSipatBuilder({ basePath, canEditThemes, template }: { basePath: string; canEditThemes: boolean; template: boolean }) {
  const navigate = useNavigate();
  const params = useParams();
  const [search, setSearch] = useSearchParams();
  const unitScope = useUnitScope();
  const { ask, capabilities: portalCapabilities, readOnly, explain } = usePlan();
  const isNew = !template && params.sipatId === 'nova';
  const templateId = template ? params.courseId ?? '' : '';
  const state = useBuilderState(isNew);
  const { sipat, name, days, dirty, undelivered, naming, notice, setNotice, limit, opensByDay, removed, setRemoved, setShowIssues, plans } = state;
  const capabilities = portalCapabilities ?? state.capabilities;
  const mode = builderMode({ template, canEditThemes, isNew, capabilities, demonstration: search.get('montar') === '1', sipat, plans });
  const { held, tasting, fixed, published } = mode;
  const taste = (on: boolean) => setSearch(current => {
    const next = new URLSearchParams(current);
    if (on) next.set('montar', '1'); else next.delete('montar');
    return next;
  }, { replace: true });
  const newAudience = useNewAudience({ isNew, held, unitScope, setError: state.setError });
  // kept the moment it exists, address included: when its days do not save, the next try goes on from it instead of creating another
  const createTraining: typeof newAudience.createTraining = async (data) => {
    const created = await newAudience.createTraining(data);
    state.sipatRef.current = created;
    state.setSipat(created);
    // without the router, which would load the page again
    if (isNew) window.history.replaceState(window.history.state, '', `${basePath}/${created.id}`);
    return created;
  };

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
  const dates = datesOf(days, limit);
  const { firstDate, lastDate } = dates;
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

  const edits = useBoardEdits(state, { tasting, catalog, trainings, firstDate });
  // a training of the operation, open to be seen before the company uses it
  const readyId = held && isNew ? search.get('pronto') : null;
  const { ready, adrift, looking, leaveTaste } = useTaste(state, { readyId, isNew, fixed, tasting, basePath, taste, load });
  const { save, store, publish } = useBuilderSave(state, { isNew, template, templateId, held, published, basePath, firstDate, lastDate, issueCount, checkIssues, createTraining, ask });
  const canAutoSave = useAutoSave(state, { template, held, firstDate, lastDate, createTraining });
  const rename = useRename(state, { tasting, template, templateId, touch: edits.touch });
  const actions = useTrainingActions(state, { basePath, canEditThemes, template, templateId, held, fixed, unitScope, save, store, taste, ask });
  const copyTraining = useCopyTraining(state, { isNew, basePath, createTraining });

  function copyFromTemplate(source: PlatformCourse) {
    if (!catalog) return;
    setCopying(false);
    if (fixed) { ask('duplicate'); return; }
    edits.fromTemplate(source);
  }

  async function copyFrom(sourceId: string) {
    setCopying(false);
    if (held) { ask('duplicate'); return; }
    await copyTraining(sourceId);
  }

  return {
    basePath, canEditThemes, template, navigate, addressSaysAudience: search.get('para-quem') === '1', unitScope, ask, readOnly, explain,
    state, capabilities, mode, taste, newAudience, catalog, trainings, refreshContent, load, leavingTo, setLeavingTo, arriving, sendToDay,
    training, setTraining, copying, setCopying, confirmingLaunch, setConfirmingLaunch, confirmingEnd, setConfirmingEnd, using, setUsing,
    previewing, setPreviewing, totals, dates, issues, issueCount, checkIssues, edits, readyId, ready, adrift, looking, leaveTaste,
    store, publish, canAutoSave, rename, actions, copyFromTemplate, copyFrom,
  };
}

export type SipatBuilder = ReturnType<typeof useSipatBuilder>;
