import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { cancelSipatEvent, deleteSipat, launchSipat, listSipatPlans, openSipatWeek, reactivateSipatEvent, setTrainingCover, type SipatEvent } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';
import { duplicateTraining, myGroups } from '@/trainings/duplicateTraining';
import { copyTrainingLink } from '@/trainings/trainingLink';
import type { UnitScope } from '@/trainings/audience/unitScope';
import type { SipatsData } from './useSipatsData';

/** What a card of the list does with its training; one at a time, told at the top of the page. */
export function useSipatActions({ data, basePath, operator, unitScope }: { data: SipatsData; basePath: string; operator: boolean; unitScope: UnitScope }) {
  const navigate = useNavigate();
  const { summaries, registry, setEvents, setPlans, setError } = data;
  const [notice, setNotice] = useState('');
  // the training an action is running on (reactivate, duplicate, delete, open in the editor)
  const [working, setWorking] = useState<string | null>(null);
  // the draft about to be published, while who receives it is said
  const [publishing, setPublishing] = useState<SipatEvent | null>(null);

  async function run(event: SipatEvent, action: () => Promise<void>) {
    setWorking(event.id); setError(''); setNotice('');
    try { await action(); } catch (failure) { setError(getErrorMessage(failure)); } finally { setWorking(null); }
  }

  const reactivate = (event: SipatEvent) => run(event, async () => {
    const back = await reactivateSipatEvent(event.id);
    setEvents(known => (known ?? []).map(item => (item.id === back.id ? back : item)));
    setNotice(`"${back.title}" voltou como rascunho. Abra, confira os dias e publique de novo.`);
  });

  /** The pencil: the training in the video editor. The company has its own page; the operation edits in Conteúdo. */
  const edit = (event: SipatEvent) => run(event, async () => {
    if (!operator) { navigate(`${basePath}/${event.id}/editar`); return; }
    // the card already knows the training's content; an ended one opens too
    const courseId = summaries.get(event.id)?.courseId ?? (await openSipatWeek(event.id)).courseId;
    navigate(`/platform/courses/${courseId}/edit`);
  });

  /** A new draft for the same people (the company's, copied by a coordinator, is for their units), with the same days; the dates are set on the copy. */
  const duplicate = (event: SipatEvent) => run(event, async () => {
    const summary = summaries.get(event.id);
    const copy = await duplicateTraining(event, { hasDays: (summary?.days ?? 0) > 0, targets: summary?.own !== false ? undefined : myGroups(unitScope) });
    // in a company with units its "Para quem" opens right away, to be changed
    navigate(`${basePath}/${copy}${registry?.units.some(unit => unit.isActive) ? '?para-quem=1' : ''}`);
  });

  /** The link to hand to the people who will take the training: they sign in and land on it. */
  const share = (event: SipatEvent) => run(event, async () => {
    const { link, copied } = await copyTrainingLink(event.id, basePath, operator);
    setNotice(copied ? `Link de "${event.title}" copiado. Quem abrir entra com o seu login e cai neste treinamento.` : `Link de "${event.title}": ${link}`);
  });

  /** The picture of the training's card: sent right from the card, and the card shows it at once. */
  const changeCover = (event: SipatEvent, image: File) => run(event, async () => {
    const courseId = summaries.get(event.id)?.courseId;
    if (!courseId) return;
    await setTrainingCover(courseId, image);
    setPlans(await listSipatPlans());
    setNotice(`Capa de "${event.title}" trocada.`);
  });

  /** Out for the participants: each day is delivered to who the training is for. */
  const publish = (event: SipatEvent) => {
    setPublishing(null);
    void run(event, async () => {
      await launchSipat(event.id);
      setEvents(known => (known ?? []).map(item => (item.id === event.id ? { ...item, status: 'Published' } : item)));
      setNotice(`"${event.title}" foi publicado.`);
    });
  };

  /** Ended: it leaves the participants, stays in the list as "Encerrado", and can be brought back. */
  const end = (event: SipatEvent) => {
    if (!window.confirm(`Encerrar "${event.title}"? Ele sai da área dos participantes. O que já foi feito continua no histórico, e dá para reativar depois.`)) return;
    void run(event, async () => {
      const ended = await cancelSipatEvent(event.id);
      setEvents(known => (known ?? []).map(item => (item.id === ended.id ? ended : item)));
      setNotice(`"${ended.title}" foi encerrado e saiu da área dos participantes. Dá para reativá-lo pelo menu do card.`);
    });
  };

  const remove = (event: SipatEvent) => {
    if (!window.confirm(`Excluir "${event.title}"? Os dias montados e a capa são apagados e, se ele já foi encerrado, também o progresso e os pontos de quem fez. Os certificados continuam com as pessoas. Isso não pode ser desfeito.`)) return;
    void run(event, async () => {
      await deleteSipat(event.id);
      setEvents(known => (known ?? []).filter(item => item.id !== event.id));
      setNotice(`"${event.title}" foi excluído.`);
    });
  };

  return { notice, working, publishing, setPublishing, reactivate, edit, duplicate, share, changeCover, publish, end, remove };
}

export type SipatActions = ReturnType<typeof useSipatActions>;
