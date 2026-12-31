import { Lock, Tags, Trash2 } from 'lucide-react';
import { useRef } from 'react';
import { isExternal, isExtra, videoProvider, type PlatformCourseVideo } from '@/api';
import { Button } from '@/components/ui/button';
import { formatBytes, formatDuration, pluralize } from '@/courseEditor/courseFormat';
import InlineText from '@/courseEditor/InlineText';
import { DrillText } from '@/drill/DrillNumber';
import { cn } from '@/lib/utils';
import type { CaptionActions } from './captionActions';
import type { LibraryItem } from './libraryItem';
import VideoCardMenu from './VideoCardMenu';
import VideoCardStage from './VideoCardStage';

/**
 * A video, as the library always showed it: a card with the video on top (its picture, and a click plays it right
 * there), its name, length and size, who it is private to, its assuntos with "Editar", and where it is used. A check
 * on the corner picks several; a picture of its own and deleting are behind "⋯".
 */
export default function VideoCard({ item, checked, playing, onCheck, onPlay, onRename, onThumbnail, onRemove, onUses, onAssociate, captions, subjects, privateTo }: {
  item: LibraryItem; checked: boolean; playing: boolean; onCheck: (checked: boolean) => void; onPlay: () => void; onRemove: () => void; /** Which trainings have it. */ onUses: () => void;
  onRename: (title: string) => void; onThumbnail: (image: File | null) => void; onAssociate?: () => void;
  /** The operation's (a company's page has none). */
  captions?: CaptionActions; subjects: string[]; privateTo: string[];
}) {
  const { video, trainings, uses } = item;
  const nameField = useRef<HTMLDivElement>(null);
  const length = lengthText(video);
  const facts = [isExternal(video) && video.durationMilliseconds > 0 ? videoProvider(video) : '', length, !isExternal(video) && video.sizeBytes > 0 ? formatBytes(video.sizeBytes) : ''].filter(Boolean);
  return <article className={cn('group/card flex h-full min-w-0 flex-col overflow-hidden rounded-[1.25rem] border bg-card shadow-[0_1px_2px_--alpha(var(--color-forest)/5%)] transition-[box-shadow,border-color,translate] duration-200 ease-out hover:shadow-[0_14px_30px_-18px_--alpha(var(--color-forest)/45%)] motion-safe:hover:-translate-y-0.5',
    checked ? 'border-primary ring-1 ring-primary' : 'border-edge hover:border-forest/40')}>
    <VideoCardStage checked={checked} length={length} onCheck={onCheck} onPlay={onPlay} playing={playing} video={video} withCaptions={!!captions} />

    {/* one bounded column: left to auto, the nowrap assunto line sized the column to its whole text and pushed the title, the menu and "Editar" past the card */}
    <div className="grid min-w-0 flex-1 grid-cols-[minmax(0,1fr)] content-start gap-2 px-4 pt-3.5 pb-3">
      <div className="flex items-start gap-1">
        <div className="-ml-1.5 min-w-0 flex-1" data-write ref={nameField}>
          <InlineText className="text-[1.0625rem] font-extrabold tracking-[-0.01em] text-forest" label={`Nome do vídeo ${video.title}`} onCommit={onRename} value={video.title} />
        </div>
        <VideoCardMenu captions={captions} item={item} nameField={nameField} onRemove={onRemove} onThumbnail={onThumbnail} />
      </div>
      <p className="m-0 text-[0.8125rem] tabular-nums text-muted-foreground">{facts.join(' · ')}</p>
      {privateTo.length > 0 && <p className="m-0 flex items-center gap-1.5 text-[0.8125rem] font-semibold text-warning">
        <Lock aria-hidden="true" className="size-3.5 shrink-0" /><span className="min-w-0 truncate">Privado: <span data-no-translate>{privateTo.join(', ')}</span></span>
      </p>}
      {/* the assuntos of the video, with the way to change them (and the companies it is private to) */}
      {onAssociate && <button data-write className="m-0 flex min-h-9 w-full cursor-pointer items-center gap-2 rounded-lg border border-border bg-transparent px-2.5 text-left text-[0.8125rem] transition-colors hover:border-primary/50 hover:bg-accent/50" onClick={onAssociate} type="button">
        <Tags aria-hidden="true" className="size-3.5 shrink-0 text-muted-foreground" />
        <span className={cn('min-w-0 flex-1 truncate', subjects.length === 0 && 'text-muted-foreground')} data-no-translate={subjects.length > 0 || undefined}>{subjects.length > 0 ? subjects.join(' · ') : 'Sem assunto'}</span>
        <span className="shrink-0 text-xs font-semibold text-primary">Editar</span>
      </button>}
    </div>

    <footer className="flex items-center justify-between gap-2 border-t border-edge px-4 py-2.5">
      {uses > 0
        ? <DrillText className="inline-block max-w-full min-w-0 rounded-full bg-accent px-2.5 py-0.5 text-xs font-semibold" onOpen={onUses} says="Ver em quais treinamentos">
          <span className="block truncate">{trainings.length === 1 ? `Usado em ${trainings[0].title}` : `Usado em ${pluralize(uses, 'treinamento', 'treinamentos')}`}</span>
        </DrillText>
        : <span className="min-w-0 truncate rounded-full bg-warning-soft px-2.5 py-0.5 text-xs font-semibold text-warning">Ainda não usado em treinamentos</span>}
      <Button aria-label={`Excluir vídeo ${video.title}`} data-write onClick={onRemove} size="icon-sm" title="Excluir vídeo" variant="ghost"><Trash2 /></Button>
    </footer>
  </article>;
}

/** How long the video is, or where an extra of unknown length comes from. */
const lengthText = (video: PlatformCourseVideo) => (isExtra(video) && video.durationMilliseconds <= 0 ? videoProvider(video) : formatDuration(video.durationMilliseconds));
