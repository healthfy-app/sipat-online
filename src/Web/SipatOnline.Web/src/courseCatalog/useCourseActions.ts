import {
  cancelSipatEvent, copySipatPlan, createSipatEvent, deletePlatformCourse, deleteSipat, inCompany, launchSipat, reactivateSipatEvent,
  type PlatformCourse,
} from '@/api';
import { addDays, brasiliaToday } from '@/access/dates';
import { copyTitle } from '@/trainings/duplicateTraining';
import { copyTrainingLink } from '@/trainings/trainingLink';
import type { CourseOwner } from './catalogFilters';
import type { CourseActions } from './CoursesPanel';
import { getErrorMessage } from '@/lib/errorMessage';

/** What the list of trainings does with each one; a company's training is changed in that company, from here. */
export function useCourseActions({ owners, setBusy: setIsDeleting, onOpen, onDuplicate, onError, onProgramsChanged }: {
  owners: Map<string, CourseOwner>; setBusy: (busy: boolean) => void;
  onOpen: (course: PlatformCourse) => void; onDuplicate: (course: PlatformCourse) => void;
  onError: (message: string) => void; onProgramsChanged: (message: string) => Promise<void>;
}): CourseActions {
  /** One change to a training from the list: the list reloads and says what happened, or says why it could not. */
  async function change(action: () => Promise<string>) {
    onError('');
    setIsDeleting(true);
    try {
      await onProgramsChanged(await action());
    } catch (failure) {
      onError(getErrorMessage(failure));
    } finally {
      setIsDeleting(false);
    }
  }

  // a company's training is changed in that company, from here: the same calls its own list makes
  return {
    onEdit: onOpen,
    onDuplicate: (course) => {
      const owner = owners.get(course.id);
      if (!owner) { onDuplicate(course); return; }
      void change(async () => {
        const today = brasiliaToday();
        const tomorrow = addDays(today, 1);
        const copy = await inCompany(owner.tenantId, () => createSipatEvent({ title: copyTitle(course.title), description: course.description, startsAt: `${today}T00:00:00.000Z`, endsAt: `${tomorrow}T00:00:00.000Z`, audienceFrom: owner.sipatEventId }));
        if ((owner.days ?? 0) > 0) await inCompany(owner.tenantId, () => copySipatPlan(copy.id, owner.sipatEventId));
        return `"${copy.title}" foi criado como rascunho em ${owner.companyName}. Abra para acertar as datas.`;
      });
    },
    onDelete: (course) => {
      const owner = owners.get(course.id);
      if (!window.confirm(owner
        ? `Excluir "${course.title}", de ${owner.companyName}? Os dias montados e a capa são apagados e, se ele já foi encerrado, também o progresso e os pontos de quem fez. Os certificados continuam com as pessoas. Isso não pode ser desfeito.`
        :`Excluir o template "${course.title}"? As empresas que já copiaram este treinamento continuam com a cópia delas, e os vídeos continuam na biblioteca.`)) return;
      void change(async () => {
        if (owner) await inCompany(owner.tenantId, () => deleteSipat(owner.sipatEventId)); else await deletePlatformCourse(course.id);
        return `O treinamento "${course.title}" foi excluído.`;
      });
    },
    onPublish: (course, owner) => {
      if (!window.confirm(`Publicar "${course.title}", de ${owner.companyName}? Os participantes passam a ver os dias do treinamento.`)) return;
      void change(async () => { await inCompany(owner.tenantId, () => launchSipat(owner.sipatEventId)); return `"${course.title}" foi publicado.`; });
    },
    onEnd: (course, owner) => {
      if (!window.confirm(`Encerrar "${course.title}", de ${owner.companyName}? Ele sai da área dos participantes. O que já foi feito continua no histórico, e dá para reativar depois.`)) return;
      void change(async () => { await inCompany(owner.tenantId, () => cancelSipatEvent(owner.sipatEventId)); return `"${course.title}" foi encerrado. Para vê-lo de novo, escolha "Encerrado" no filtro.`; });
    },
    onReactivate: (course, owner) => void change(async () => {
      await inCompany(owner.tenantId, () => reactivateSipatEvent(owner.sipatEventId));
      return `"${course.title}" voltou como rascunho. Abra, confira os dias e publique de novo.`;
    }),
    onShare: (course, owner) => void change(async () => {
      const { link, copied } = await copyTrainingLink(owner.sipatEventId, `/platform/companies/${owner.tenantId}/treinamentos`, true);
      return copied ? `Link de "${course.title}" copiado. Quem abrir entra com o seu login e cai neste treinamento.` : `Link de "${course.title}": ${link}`;
    }),
  };
}
