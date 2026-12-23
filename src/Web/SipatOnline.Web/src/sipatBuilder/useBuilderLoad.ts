import { useCallback, useEffect } from 'react';
import { getCompanyCapabilities, getSipatCatalog, getSipatPlan, getTemplateDays, getTrainingSchedule, listPlatformCourses, listSipatPlans } from '@/api';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { findSipatEvent } from './findSipatEvent';
import { listAllSipatEvents } from './listAllSipatEvents';
import { addDays, fromProgramDay } from './model';
import type { BuilderContent } from './useBuilderContent';
import type { BuilderState } from './useBuilderState';

/** Brings the training of the address (or the template) and its catalog onto the board; returns the way to bring them again. */
export function useBuilderLoad(state: BuilderState, { isNew, sipatId, template, templateId, fetchContent, applyContent }: {
  isNew: boolean; sipatId: string | undefined; template: boolean; templateId: string;
  fetchContent: () => Promise<BuilderContent>; applyContent: (content: BuilderContent) => void;
}) {
  const {
    setLoading, setError, setTemplateCourse, setName, setDays, setLimit, setOpensByDay, setCapabilities, setPlans, setOthers, setMissing, setSipat,
  } = state;
  const load = useCallback(async () => {
    setLoading(true); setError('');
    try {
      if (template) {
        const [content, all] = await Promise.all([fetchContent(), listPlatformCourses()]);
        const found = all.find(item => item.id === templateId && !item.tenantId);
        applyContent(content);
        if (!found) { setError('Não encontrei este treinamento.'); return; }
        setTemplateCourse(found); setName(found.title);
        setDays((await getTemplateDays(templateId)).map(fromProgramDay));
        const schedule = await getTrainingSchedule(templateId).catch(() => null);
        setLimit(schedule?.endsOn ?? '');
        setOpensByDay(schedule?.opensByDay ?? false);
        return;
      }
      // the one of the address is asked by itself; all of them come for the days to be copied from
      const [content, events, summaries, allowed, found] = await Promise.all([
        getSipatCatalog(), listAllSipatEvents(), listSipatPlans(), getCompanyCapabilities().catch(() => null), !isNew && sipatId ? findSipatEvent(sipatId) : null]);
      setCapabilities(allowed);
      applyContent(content);
      setPlans(summaries);
      setOthers(events);
      if (!isNew && sipatId) {
        setMissing(!found);
        if (!found) return;
        setSipat(found); setName(found.title);
        // the training ends the day before `endsAt`: its last day, or its limit date when that is further ahead
        setLimit(addDays(found.endsAt.slice(0, 10), -1));
        setOpensByDay(summaries.some(plan => plan.sipatEventId === found.id && plan.opensByDay));
        setDays((await getSipatPlan(found.id)).map(fromProgramDay));
      } else {
        const year = new Date().getFullYear();
        setName(current => current || `SIPAT ${year}`);
      }
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally { setLoading(false); }
  }, [isNew, sipatId, applyContent, template, templateId, fetchContent, setLoading, setError, setTemplateCourse, setName, setDays, setLimit, setOpensByDay,
    setCapabilities, setPlans, setOthers, setMissing, setSipat]);
  useEffect(() => { void load(); }, [load]);
  return load;
}
