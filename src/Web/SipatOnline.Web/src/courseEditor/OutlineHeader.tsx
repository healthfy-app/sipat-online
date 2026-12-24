import type { Ref } from 'react';
import type { PlatformCourse, PlatformCourseStatus } from '@/api';
import { Badge } from '@/components/ui/badge';
import TrainingTitle from '@/trainings/TrainingTitle';
import { extrasSuffix, houseVideos, pluralize, statusLabels } from './courseFormat';
import InlineText from './InlineText';
import type { EditorLocks, OutlineActions } from './outlineContract';
import { leadingInitials } from '@/lib/initials';

/** The top of the list: the cover, the training's name and where it stands. */
export default function OutlineHeader({ course, status, title, headingRef, busy, actions, week, locks, onCover, onRename }: {
  course: PlatformCourse; status: PlatformCourseStatus; title: string; headingRef: Ref<HTMLHeadingElement>;
  busy: boolean; actions: OutlineActions; week: boolean; locks: EditorLocks;
  onCover?: () => void; onRename?: (title: string) => Promise<void>;
}) {
  const house = houseVideos(course.videos);
  return (
    <header className="flex items-center gap-3 border-b border-border p-4">
      {onCover && (!locks.details || locks.onLocked)
        ? <button aria-label="Trocar a capa do treinamento" className="m-0 min-h-0 shrink-0 cursor-pointer rounded-sm border-0 bg-transparent p-0 transition-opacity hover:opacity-80" onClick={onCover} title="Trocar a capa" type="button"><CourseThumb coverUrl={course.coverUrl} title={title} /></button>
        : <CourseThumb coverUrl={course.coverUrl} title={title} />}
      <div className="grid min-w-0 flex-1 gap-1">
        {week && onRename
          ? <div className="flex min-w-0 flex-wrap items-center gap-x-2.5 gap-y-1 px-1.5">
            <TrainingTitle className="m-0 text-sm font-semibold leading-snug focus:outline-none" compact editable fallback={course.title} headingRef={headingRef} onCommit={onRename} openClassName="w-full" value={title} />
          </div>
          : <h1 className="m-0 text-sm font-semibold leading-snug focus:outline-none" ref={headingRef} tabIndex={-1}>
            {/* where the plan holds it, the training's own name is only read */}
            {week ? <span data-no-translate>{title}</span> : <InlineText className="font-semibold" disabled={busy || locks.details} label="Renomear treinamento" onCommit={actions.onTitle} value={title || course.title} />}
          </h1>}
        <div className="flex flex-wrap items-center gap-2 px-1.5 text-xs text-muted-foreground">
          {week
            ? <Badge variant="default">Treinamento da empresa</Badge>
            : <Badge variant={status === 'Published' ? 'default' : 'warning'}>{statusLabels[status]}</Badge>}
          <span>{pluralize(house.length, 'vídeo', 'vídeos')}{extrasSuffix(course.videos.length - house.length)}</span>
        </div>
      </div>
    </header>
  );
}

function CourseThumb({ coverUrl, title }: { coverUrl: string | null; title: string }) {
  if (coverUrl) return <img alt="" className="size-11 shrink-0 rounded-sm object-cover" src={coverUrl} />;
  const initials = leadingInitials(title);
  return (
    <span aria-hidden="true" className="grid size-11 shrink-0 place-items-center rounded-sm bg-[linear-gradient(140deg,var(--brand-primary),var(--color-forest))] text-sm font-bold text-white">
      {initials || 'S'}
    </span>
  );
}
