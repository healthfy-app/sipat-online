import type { PlatformCourse } from '@/api';
import { extrasSuffix, houseVideos, pluralize } from '@/courseEditor/courseFormat';
import { phaseLabel } from '@/sipatBuilder/sipatPhase';
import TrainingCard from '@/trainings/card/TrainingCard';
import { periodLabel, runtime } from '@/trainings/trainingFormat';
import { coursePhase, type CourseOwner } from './catalogFilters';
import type { CourseActions } from './CoursesPanel';

/** What the training holds: its days, when it has them, and its videos. */
function courseStats(course: PlatformCourse, owner: CourseOwner | undefined): string {
  const house = houseVideos(course.videos);
  const duration = house.reduce((sum, video) => sum + video.durationMilliseconds, 0);
  const days = owner?.days ?? course.lessons?.length ?? 0;
  const videos = `${pluralize(house.length, 'vídeo', 'vídeos')}${house.length > 0 ? ` · ${runtime(duration)}` : ''}${extrasSuffix(course.videos.length - house.length)}`;
  return days > 0 ? `${pluralize(days, 'dia', 'dias')} · ${videos}` : videos;
}

/** The card of a training in the operation's list: a company's, or a template. */
export default function CourseCard({ course, owner, category, busy, actions }: {
  course: PlatformCourse; owner: CourseOwner | undefined; category: string | null | undefined; busy: boolean; actions: CourseActions;
}) {
  const phase = coursePhase(course, owner);
  const stats = courseStats(course, owner);

  return (
    <TrainingCard
      busy={busy}
      cover={course.coverUrl}
      ended={phase === 'cancelled'}
      live={phase === 'published' || phase === 'running'}
      onDelete={() => actions.onDelete(course)}
      onDuplicate={() => actions.onDuplicate(course)}
      onEdit={() => actions.onEdit(course)}
      onEnd={owner && phase !== 'cancelled' ? () => actions.onEnd(course, owner) : undefined}
      onPublish={owner && phase === 'created' ? () => actions.onPublish(course, owner) : undefined}
      onReactivate={owner && phase === 'cancelled' ? () => actions.onReactivate(course, owner) : undefined}
      onShare={owner?.status === 'Published' ? () => actions.onShare(course, owner) : undefined}
      // the card opens the days: a company's training in that company, a template on the same board without dates
      openTo={owner ? `/platform/companies/${owner.tenantId}/treinamentos/${owner.sipatEventId}` : `/platform/courses/${course.id}`}
      owner={owner ? <span data-no-translate>{owner.companyName}</span> : 'Template'}
      period={owner?.startsAt && owner.endsAt ? periodLabel(owner.startsAt, owner.endsAt) : null}
      phase={phaseLabel[phase]}
      stats={stats}
      title={course.title}
    >
      {category && <span className="text-[0.75rem] font-bold uppercase tracking-[0.06em] text-ink-soft" data-no-translate>{category}</span>}
    </TrainingCard>
  );
}
