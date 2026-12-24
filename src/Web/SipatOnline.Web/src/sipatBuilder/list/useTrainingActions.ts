import { useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { cancelSipatEvent, listSipatPlans, openSipatWeek, setTrainingCover } from '@/api';
import type { PlanLock } from '@/plans/offers';
import { duplicateTraining, myGroups } from '@/trainings/duplicateTraining';
import { copyTrainingLink } from '@/trainings/trainingLink';
import type { UnitScope } from '@/trainings/audience/unitScope';
import type { BuilderState } from '@/sipatBuilder/useBuilderState';
import { getErrorMessage } from '@/lib/errorMessage';

/** What is done with the training as a whole: its cover, link, copy, end, and opening it in the video editor. */
export function useTrainingActions(state: BuilderState, { basePath, canEditThemes, template, templateId, held, fixed, unitScope, save, store, taste, ask }: {
  basePath: string; canEditThemes: boolean; template: boolean; templateId: string; held: boolean; fixed: boolean; unitScope: UnitScope;
  save: (skipChecks?: boolean) => Promise<string | null>;
  store: (skipChecks?: boolean) => Promise<{ id: string; delivered: boolean } | null>;
  taste: (on: boolean) => void;
  ask: (lock: PlanLock) => void;
}) {
  const navigate = useNavigate();
  const { sipat, days, plans, dirty, undelivered, naming, setBusy, setError, setNotice, setPlans, setSipat, setDirty, setUndelivered } = state;

  // the picture of the training's card, changed from here too
  const coverPicker = useRef<HTMLInputElement>(null);
  async function changeCover(image: File) {
    const courseId = plans.find(item => item.sipatEventId === sipat?.id)?.courseId;
    if (!courseId) { setError('Salve o treinamento antes de escolher a capa.'); return; }
    setError('');
    try {
      await setTrainingCover(courseId, image);
      setPlans(await listSipatPlans());
      setNotice('Capa do treinamento trocada. Ela aparece no card da lista.');
    } catch (failure) { setError(getErrorMessage(failure)); }
  }

  /** A draft of theirs with the same days, made from one they only see. */
  async function makeMine() {
    if (!sipat) return;
    setBusy(true); setError('');
    try {
      const copy = await duplicateTraining(sipat, { hasDays: days.length > 0, targets: myGroups(unitScope) });
      navigate(`${basePath}/${copy}?para-quem=1`);
    } catch (failure) { setError(getErrorMessage(failure)); } finally { setBusy(false); }
  }

  /** The link to hand to the people who will take the training: they sign in and land on it. */
  async function share() {
    if (!sipat) return;
    setError('');
    try {
      const { link, copied } = await copyTrainingLink(sipat.id, basePath, canEditThemes);
      setNotice(copied ? 'Link copiado. Quem abrir entra com o seu login e cai neste treinamento.' : `Link do treinamento: ${link}`);
    } catch (failure) { setError(getErrorMessage(failure)); }
  }

  async function end() {
    if (!sipat) return;
    setBusy(true); setError('');
    if (naming.current) await naming.current;
    try {
      const cancelled = await cancelSipatEvent(sipat.id);
      setSipat(cancelled); setDirty(false);
      setNotice('Treinamento encerrado.');
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally { setBusy(false); }
  }

  /** The pencil: saves what is pending and opens this same training in the video editor. */
  async function editWeek() {
    // a name just typed goes first, and the editor reads it; refused, it is in its field with the reason
    if (naming.current && !(await naming.current)) return;
    // the plan holds the training as it is: the editor (or, for a ready one, the board) opens to be tried
    if (held) { if (sipat) navigate(`${basePath}/${sipat.id}/editar`); else if (fixed) taste(true); else ask('grid'); return; }
    if (template) {
      if (dirty && !(await save(true))) return;
      navigate(`/platform/courses/${templateId}/edit`);
      return;
    }
    const stored = dirty || !sipat ? await store(true) : { id: sipat.id, delivered: !undelivered };
    if (!stored) return;
    const { id } = stored;
    // what did not get to the participants from here goes when the editor closes
    const toEditor = { undelivered: !stored.delivered };
    // the company's administrator has its own editor page; the operation edits in Conteúdo
    if (!canEditThemes) { navigate(`${basePath}/${id}/editar`, { state: toEditor }); return; }
    setBusy(true); setError('');
    try {
      const { courseId } = await openSipatWeek(id);
      setDirty(false); setUndelivered(false);
      navigate(`/platform/courses/${courseId}/edit`, { state: toEditor });
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  return { coverPicker, changeCover, makeMine, share, end, editWeek };
}
