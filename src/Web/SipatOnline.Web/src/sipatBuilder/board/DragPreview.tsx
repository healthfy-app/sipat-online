import { Gamepad2, Play } from 'lucide-react';
import type { GameModule } from '@/api';
import { gameTypeLabel } from '@/courseEditor/courseTrack';
import { cn } from '@/lib/utils';
import VideoThumbnail from '@/videoLibrary/VideoThumbnail';
import type { CatalogVideo, Subject } from '@/sipatBuilder/model';
import SubjectCover from '@/sipatBuilder/day/SubjectCover';
import { subjectSummary } from '@/sipatBuilder/day/subjectSummary';
import { videoTime } from '@/sipatBuilder/tray/VideoCard';

/**
 * What rides under the pointer while dragging: the same card, lifted (a little bigger, tilted, with a deep shadow), so
 * the operator sees what is being carried the whole way to the day.
 */
export default function DragPreview({ data }: { data: { video?: CatalogVideo; subject?: Subject; game?: GameModule } }) {
  const lifted = 'flex w-60 rotate-[-2deg] scale-[1.03] cursor-grabbing items-center gap-2 rounded-[0.875rem] border p-2 shadow-overlay motion-reduce:rotate-0 motion-reduce:scale-100';
  if (data.game) return <div className={cn(lifted, 'border-warning bg-card')}>
    <span className="grid size-8 shrink-0 place-items-center rounded-full border border-warning/50 bg-warning-soft text-warning"><Gamepad2 aria-hidden="true" className="size-4" /></span>
    <div className="grid min-w-0 flex-1 gap-0.5">
      <strong className="line-clamp-2 text-[0.8125rem] leading-tight" data-no-translate>{data.game.title}</strong>
      <span className="text-xs text-muted-foreground">{gameTypeLabel(data.game)}</span>
    </div>
  </div>;
  if (data.video) return <div className={cn(lifted, 'h-16 w-64 border-primary bg-card p-1.5 pr-2.5')}>
    {/* the picture goes along, so what is carried is recognised all the way to the day */}
    <span className="relative grid aspect-video w-24 shrink-0 place-items-center overflow-hidden rounded-lg bg-moss-780 text-white">
      {data.video.source && <VideoThumbnail video={data.video.source} />}
      <span aria-hidden="true" className="relative grid size-6 place-items-center rounded-full bg-black/55"><Play className="size-3 translate-x-px fill-current" /></span>
    </span>
    <div className="grid min-w-0 flex-1 gap-0.5">
      <strong className="line-clamp-3 text-xs leading-tight" data-no-translate>{data.video.title}</strong>
      <span className="text-xs tabular-nums text-muted-foreground">{videoTime(data.video)}</span>
    </div>
  </div>;
  if (data.subject) return <div className={cn(lifted, 'border-primary bg-card')}>
    <SubjectCover className="size-10" subject={data.subject} />
    <div className="grid min-w-0 flex-1 gap-0.5">
      <strong className="truncate text-[0.8125rem] leading-tight" data-no-translate>{data.subject.title}</strong>
      <span className="text-xs text-muted-foreground">{subjectSummary(data.subject)}</span>
    </div>
  </div>;
  return null;
}
