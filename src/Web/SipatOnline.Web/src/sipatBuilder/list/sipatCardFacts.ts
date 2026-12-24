import { getCompanyAdministrationId, type SipatEvent, type SipatPlanSummary } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { runtime } from '@/trainings/trainingFormat';
import type { SipatPhase } from '@/sipatBuilder/sipatPhase';
import type { SipatActions } from './useSipatActions';

/** The cover on a card. An <img> cannot send the header that says which company the operation is in (also in the company's
 * own screens, in operator mode): it loads the photo from its own route. */
export function coverAddress(summary: SipatPlanSummary | undefined, operator: boolean): string | null {
  return summary?.courseId && summary.coverVersion != null
    ? `${operator || getCompanyAdministrationId() ? '/api/platform/catalog' : '/api/admin/training-editor'}/courses/${summary.courseId}/cover?v=${summary.coverVersion}`
    : null;
}

export function cardStats(summary: SipatPlanSummary | undefined): string {
  return summary && summary.days > 0
    ? `${pluralize(summary.days, 'dia', 'dias')} · ${pluralize(summary.videos, 'vídeo', 'vídeos')}${summary.durationMilliseconds ? ` · ${runtime(summary.durationMilliseconds)}` : ''}`
    : 'Dias ainda não montados';
}

/** What the card offers, by whose the training is and where it stands: what is not offered is left out of the card. */
export function cardActions(event: SipatEvent, actions: SipatActions, { summary, stage }: { summary: SipatPlanSummary | undefined; stage: SipatPhase }) {
  // theirs to change; the others, for a coordinator, are the company's: only to be seen
  const theirs = summary?.own !== false;
  const cancelled = event.status === 'Cancelled';
  return {
    onCover: theirs && summary?.courseId ? (image: File) => void actions.changeCover(event, image) : undefined,
    onDelete: theirs ? () => actions.remove(event) : undefined,
    onDuplicate: () => void actions.duplicate(event),
    onEdit: theirs ? () => void actions.edit(event) : undefined,
    onEnd: cancelled || !theirs ? undefined : () => actions.end(event),
    onPublish: stage === 'created' && theirs ? () => actions.setPublishing(event) : undefined,
    onReactivate: cancelled && theirs ? () => void actions.reactivate(event) : undefined,
    onShare: event.status === 'Published' ? () => void actions.share(event) : undefined,
  };
}
