import { useNavigate } from 'react-router-dom';
import { brasiliaToday } from '@/access/dates';
import { copySipatPlan, type createSipatEvent } from '@/api';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { addDays, fromProgramDay, isValidDate } from './model';
import type { BuilderState } from './useBuilderState';

/** The days of another training of the company, copied onto this draft (creating it when it does not exist yet). */
export function useCopyTraining(state: BuilderState, { isNew, basePath, createTraining }: {
  isNew: boolean; basePath: string;
  createTraining: (data: Parameters<typeof createSipatEvent>[0]) => ReturnType<typeof createSipatEvent>;
}) {
  const navigate = useNavigate();
  const { sipat, name, startDate, plans, setBusy, setError, setSipat, setDays, setOpensByDay, setStage, setDirty, setNotice } = state;
  return async function copyFrom(sourceId: string) {
    setBusy(true); setError('');
    try {
      let target = sipat?.id;
      if (!target) {
        const first = isValidDate(startDate) ? startDate : brasiliaToday();
        const created = await createTraining({ title: name.trim() || `SIPAT ${new Date().getFullYear()}`, description: null, startsAt: `${first}T00:00:00.000Z`, endsAt: `${addDays(first, 1)}T00:00:00.000Z` });
        setSipat(created); target = created.id;
      }
      const copied = (await copySipatPlan(target, sourceId)).map(fromProgramDay);
      const base = isValidDate(startDate) ? startDate : null;
      setDays(copied.map((day, index) => ({ ...day, date: base ? addDays(base, index) : '' })));
      // the copy opens as the training it came from
      setOpensByDay(plans.some(plan => plan.sipatEventId === sourceId && plan.opensByDay));
      setStage('grid'); setDirty(true);
      setNotice('Dias copiados. Defina as datas e confira os assuntos antes de publicar.');
      if (isNew) navigate(`${basePath}/${target}`, { replace: true });
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally { setBusy(false); }
  };
}
