import { useNavigate } from 'react-router-dom';
import { launchSipat, saveSipatPlan, saveTemplateDays, updateSipatEvent, type createSipatEvent } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { overNote } from '@/trainings/deliverOnLeaving';
import { partWord } from '@/trainings/partWord';
import type { PlanLock } from '@/plans/offers';
import { endsOnOf, withPeriod } from './builderDays';
import { listAllSipatEvents } from './list/listAllSipatEvents';
import { addDays, isValidDate, toProgramDay, withDayWord } from './model';
import { takeSaved } from './takeSaved';
import type { BuilderState } from './useBuilderState';
import { getErrorMessage } from '@/lib/errorMessage';

/** Saving by hand: the training and its days, and, for a published one, handing them to who takes it. */
export function useBuilderSave(state: BuilderState, { isNew, template, templateId, held, published, basePath, firstDate, lastDate, issueCount, checkIssues, createTraining, ask }: {
  isNew: boolean; template: boolean; templateId: string; held: boolean; published: boolean; basePath: string;
  firstDate: string; lastDate: string; issueCount: number;
  /** Marks what is missing on the days; true when nothing is. */
  checkIssues: () => boolean;
  createTraining: (data: Parameters<typeof createSipatEvent>[0]) => ReturnType<typeof createSipatEvent>;
  ask: (lock: PlanLock) => void;
}) {
  const navigate = useNavigate();
  const { startDate, saving, naming, latest, sipatRef, setBusy, setDoing, setError, setNotice, setSipat, setAutoSave, setUndelivered, setOthers } = state;

  /** Saves the SIPAT (creating it the first time) and its days; returns its id. A save already on its way goes first. */
  // the video editor fills the days itself, so opening it skips the grid's content checks
  async function save(skipChecks = false): Promise<string | null> {
    if (held) { ask('grid'); return null; }
    if (!skipChecks && !checkIssues()) return null;
    setBusy(true); setDoing('saving'); setError(''); setNotice('');
    if (saving.current) await saving.current.catch(() => null);
    if (naming.current) await naming.current;
    // the board as it is now, with what the save waited for gave it
    const sent = latest.current;
    const endsOn = endsOnOf(lastDate, sent.limit);
    try {
      if (template) {
        const saved = await saveTemplateDays(templateId, withDayWord(sent.days, partWord(sent.days.map(day => day.date))).map(toProgramDay), endsOn, sent.opensByDay);
        takeSaved(state, sent, saved, true);
        setNotice('Template salvo.');
        return templateId;
      }
      let current = sipatRef.current;
      if (!current) {
        // only a new training needs a schedule; days without dates (Módulos) keep the one it has
        const first = sent.days.find(day => day.date)?.date ?? startDate;
        if (!isValidDate(first)) { setError('Escolha a data de início do treinamento.'); return null; }
        const last = [...sent.days].reverse().find(day => day.date)?.date ?? first;
        const schedule = { startsAt: `${first}T00:00:00.000Z`, endsAt: `${addDays(last, 1)}T00:00:00.000Z` };
        current = await createTraining({ title: sent.name.trim(), description: null, ...schedule });
      } else if (current.status === 'Draft' && current.title !== sent.name.trim()) {
        current = await updateSipatEvent(current.id, { title: sent.name.trim(), description: current.description, startsAt: current.startsAt, endsAt: current.endsAt });
      }
      // untyped names go out as the board shows them ("Módulo 2" without dates, "Dia 2" with)
      const saved = await saveSipatPlan(current.id, withDayWord(sent.days, partWord(sent.days.map(day => day.date))).map(toProgramDay), endsOn, sent.opensByDay);
      // the training's period follows what was just saved
      current = withPeriod(current, firstDate, lastDate, endsOn);
      const untouched = takeSaved(state, sent, saved, true);
      setSipat(current); setAutoSave('idle');
      // a published training is not done yet: its participants come next (see store)
      if (!published) setNotice('Rascunho salvo.');
      // opening its address reads the training again: with something still unsaved, it waits for the next save
      if (isNew && untouched) navigate(`${basePath}/${current.id}`, { replace: true });
      return current.id;
    } catch (failure) {
      setError(getErrorMessage(failure));
      return null;
    } finally { setBusy(false); setDoing(null); }
  }

  /** Hands the days, as they are saved, to who the training is for. False when they did not get there, with the reason on the page. */
  async function deliver(id: string): Promise<boolean> {
    setBusy(true); setDoing('updating'); setError('');
    try {
      const result = await launchSipat(id);
      setNotice(result.over ? `Salvo. ${overNote}`
        : !published ? result.created > 0 ? `Treinamento publicado: ${pluralize(result.created, 'dia entregue', 'dias entregues')} aos participantes.` : 'Treinamento publicado e atualizado para os participantes.'
          : result.created > 0 ? `Salvo e atualizado para os participantes: ${pluralize(result.created, 'dia novo', 'dias novos')}.`
            : 'Salvo e atualizado para os participantes.');
      setUndelivered(false);
      setSipat(current => current && { ...current, status: 'Published' });
      listAllSipatEvents().then(events => {
        setOthers(events);
        setSipat(current => events.find(item => item.id === id) ?? current);
      }, () => undefined);
      return !result.over;
    } catch (failure) {
      setUndelivered(published);
      setError(`${published ? 'As alterações estão salvas, mas os participantes não foram atualizados' : 'Os dias estão salvos, mas o treinamento não foi publicado'}: ${getErrorMessage(failure)}`);
      return false;
    } finally { setBusy(false); setDoing(null); }
  }

  /**
   * The one way a training is saved by hand. In a published one, saving it and updating who takes it are the same thing,
   * done in that order, wherever it is saved from. Answers what got done; null when not even the saving was.
   */
  async function store(skipChecks = false): Promise<{ id: string; delivered: boolean } | null> {
    const id = await save(skipChecks);
    if (!id) return null;
    if (!published) return { id, delivered: true };
    // a day still without its videos is saved as it is (the pencil opens it), and is nothing to hand to anyone yet
    return { id, delivered: !(skipChecks && issueCount > 0) && await deliver(id) };
  }

  async function publish() {
    const id = await save();
    if (id) await deliver(id);
  }

  return { save, store, publish };
}
