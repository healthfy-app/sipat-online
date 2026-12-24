import { Play } from 'lucide-react';
import type { PlatformCourseVideo } from '@/api';
import SelectCheck from '@/components/ui/select-check';
import { cn } from '@/lib/utils';
import InlinePlayer from './InlinePlayer';
import { tile } from './videoTile';
import VideoThumbnail from './VideoThumbnail';

type Props = {
  video: PlatformCourseVideo;
  length: string;
  checked: boolean;
  playing: boolean;
  withCaptions: boolean;
  onCheck: (checked: boolean) => void;
  onPlay: () => void;
};

/** The top of a card: the picture, a click plays the video right there, and the check that picks it. */
export default function VideoCardStage({ video, length, checked, playing, withCaptions, onCheck, onPlay }: Props) {
  const ready = video.status === 'Ready';
  return <div className={cn(tile, 'rounded-none')}>
    {!ready
      ? <p className={cn('m-0 px-4 text-center text-sm font-medium', video.status === 'Failed' && 'text-destructive')} role="status">
        {video.status === 'Failed' ? video.processingError ?? 'Não foi possível preparar este vídeo.' : video.status === 'Uploading' ? 'Enviando o vídeo…' : 'Preparando o vídeo…'}
      </p>
      : playing
        ? <InlinePlayer video={video} withCaptions={withCaptions} />
        : <button aria-label={`Assistir ${video.title}`} className="group absolute inset-0 m-0 grid min-h-0 cursor-pointer place-items-center rounded-none border-0 bg-transparent p-0 text-white" onClick={onPlay} type="button">
          <VideoThumbnail video={video} />
          {/* a soft shade at the foot keeps the length readable on any picture */}
          <span aria-hidden="true" className="absolute inset-x-0 bottom-0 h-1/3 bg-gradient-to-t from-black/45 to-transparent" />
          <span className="relative grid size-14 place-items-center rounded-full bg-action shadow-[0_6px_18px_rgb(0_0_0/0.3)] transition-transform duration-200 group-hover:scale-105 motion-reduce:group-hover:scale-100"><Play aria-hidden="true" className="size-6 translate-x-0.5 fill-current" /></span>
          <span className="absolute right-2.5 bottom-2.5 rounded-md bg-black/55 px-1.5 py-0.5 text-xs tabular-nums">{length}</span>
        </button>}
    {!playing && <span className="absolute top-3 left-3 z-10">
      <SelectCheck checked={checked} label={`Selecionar ${video.title}`} onChange={onCheck} tone="dark" />
    </span>}
  </div>;
}
