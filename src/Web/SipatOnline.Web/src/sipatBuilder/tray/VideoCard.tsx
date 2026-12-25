import { useDraggable } from '@dnd-kit/core';
import { Check, Play } from 'lucide-react';
import { isExtra, videoProvider } from '@/api';
import ExtraBadge from '@/courseEditor/ExtraBadge';
import { cn } from '@/lib/utils';
import VideoThumbnail from '@/videoLibrary/VideoThumbnail';
import { formatClock, type CatalogVideo } from '@/sipatBuilder/model';

/** How long a video is; of an extra without a length, where it comes from. */
export const videoTime = (video: CatalogVideo) => (isExtra(video) && video.durationMs <= 0 ? videoProvider(video) : formatClock(video.durationMs));

/** A video in the list: its picture plays it, and the whole card drags onto a day. */
export default function VideoCard({ video, place, dragId = `video:${video.id}`, onPlay }: { video: CatalogVideo; place?: string; dragId?: string; onPlay?: (video: CatalogVideo) => void }) {
  const { attributes, listeners, setNodeRef, isDragging } = useDraggable({ id: dragId, data: { video } });
  // the whole card is what drags; the picture of the video only plays it
  return <div aria-label={`Arrastar o vídeo ${video.title}`} className={cn('flex h-16 w-64 short:h-12 short:p-1 cursor-grab touch-none items-center gap-2.5 rounded-[0.875rem] border p-1.5 pr-2.5 transition-[border-color,background-color,box-shadow,transform] hover:-translate-y-0.5 hover:border-primary hover:shadow-card active:cursor-grabbing motion-reduce:hover:translate-y-0',
    // already in a day: the card takes the colour of the brand, so what is left to place stands out at a glance
    place ? 'border-primary/45 bg-accent' : 'border-border bg-card', isDragging && 'opacity-40')} ref={setNodeRef} {...attributes} {...listeners}>
    {onPlay && video.source
      ? <button aria-label={`Assistir ${video.title}`} className="group/play relative m-0 grid aspect-video w-22 short:w-17 min-h-0 shrink-0 cursor-pointer place-items-center overflow-hidden rounded-lg border-0 bg-moss-780 p-0 text-white focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-ring"
        onClick={() => onPlay(video)} onKeyDown={event => event.stopPropagation()} onPointerDown={event => event.stopPropagation()} title="Assistir" type="button">
        <VideoThumbnail video={video.source} />
        <span aria-hidden="true" className="relative grid size-6 place-items-center rounded-full bg-black/55 transition-colors group-hover/play:bg-primary"><Play className="size-3 translate-x-px fill-current" /></span>
      </button>
      : <span aria-hidden="true" className="grid size-8 shrink-0 place-items-center rounded-full border border-border text-muted-foreground"><Play className="size-3.5 translate-x-px" /></span>}
    <div className="grid min-w-0 flex-1 gap-0.5">
      <strong className="line-clamp-2 text-xs leading-tight" data-no-translate title={video.title}>{video.title}</strong>
      <span className="flex min-w-0 items-center gap-1.5 overflow-hidden text-xs whitespace-nowrap tabular-nums text-muted-foreground">
        <span className="shrink-0">{videoTime(video)}</span>
        {isExtra(video) && <ExtraBadge className="shrink-0" />}
        {place && <span className="inline-flex shrink-0 items-center gap-0.5 rounded-full bg-primary px-1.5 py-px text-[0.625rem] leading-tight font-bold text-primary-foreground" title={`Já está no ${place}`}><Check aria-hidden="true" className="size-2.5" strokeWidth={3} />{place}</span>}
      </span>
    </div>
  </div>;
}
