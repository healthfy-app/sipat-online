import { ImageMinus, ImagePlus, Lock, MoreHorizontal, Pencil, Play, Tags, Trash2 } from 'lucide-react';
import { useRef, useState } from 'react';
import { getVideoCaptionState, isExternal, isExtra, videoProvider, type DubCasting, type DubVoice, type VideoCaptionState } from '@/api';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import SelectCheck from '@/components/ui/select-check';
import { formatBytes, formatDuration, pluralize } from '@/courseEditor/courseFormat';
import InlineText from '@/courseEditor/InlineText';
import { cn } from '@/lib/utils';
import CaptionMenuItems from './CaptionMenuItems';
import InlinePlayer from './InlinePlayer';
import type { LibraryItem } from './libraryItem';
import { tile } from './videoTile';
import VideoThumbnail from './VideoThumbnail';

/**
 * A video, as the library always showed it: a card with the video on top (its picture, and a click plays it right
 * there), its name, length and size, who it is private to, its assuntos with "Editar", and where it is used. A check
 * on the corner picks several; a picture of its own and deleting are behind "⋯".
 */
export default function VideoCard({ item, checked, playing, onCheck, onPlay, onRename, onThumbnail, onRemove, onAssociate, onCaption, onCaptionsOff, onDownloadCaptions, onTranslateCaptions, onUploadCaptions, onDub, onRecast, onFront, subjects, privateTo }: {
  item: LibraryItem; checked: boolean; playing: boolean; onCheck: (checked: boolean) => void; onPlay: () => void; onRemove: () => void;
  onRename: (title: string) => void; onThumbnail: (image: File | null) => void; onAssociate?: () => void;
  /** The operation's "Legendar este vídeo" (a company's page has none). */
  onCaption?: () => void; subjects: string[]; privateTo: string[];
  /** Turning the subtitles off and on, and downloading them (the operation's, once the video has subtitles). */
  onCaptionsOff?: (off: boolean) => Promise<VideoCaptionState | null>; onDownloadCaptions?: (language?: string) => void;
  /** The Spanish subtitles: asking for the translation, and sending a corrected file. */
  onTranslateCaptions?: (language?: 'es' | 'libras') => Promise<VideoCaptionState | null>; onUploadCaptions?: (file: File) => Promise<VideoCaptionState | null>;
  /** The Spanish dub: asking for it (it is spoken from the Spanish subtitles). */
  onDub?: (voice: DubCasting) => Promise<VideoCaptionState | null>;
  /** Changing the voice of one person of the dub. */
  onRecast?: (person: number, voice: DubVoice) => Promise<VideoCaptionState | null>;
  /** "Passar na frente": the subtitles in `language`, or the dub, waiting in the queue go next. */
  onFront?: (language: string, dub: boolean) => Promise<VideoCaptionState | null>;
}) {
  const { video, trainings, uses } = item;
  const ready = video.status === 'Ready';
  // what the subtitles of the video are, read when its menu opens (the list does not carry it)
  const [captionState, setCaptionState] = useState<VideoCaptionState | null>(null);
  const ownVideo = ready && !isExternal(video);
  const captionPicker = useRef<HTMLInputElement>(null);
  const picker = useRef<HTMLInputElement>(null);
  const nameField = useRef<HTMLDivElement>(null);
  const length = isExtra(video) && video.durationMilliseconds <= 0 ? videoProvider(video) : formatDuration(video.durationMilliseconds);
  const facts = [isExternal(video) && video.durationMilliseconds > 0 ? videoProvider(video) : '', length, !isExternal(video) && video.sizeBytes > 0 ? formatBytes(video.sizeBytes) : ''].filter(Boolean);
  return <article className={cn('group/card flex h-full min-w-0 flex-col overflow-hidden rounded-[1.25rem] border bg-card shadow-[0_1px_2px_--alpha(var(--color-forest)/5%)] transition-[box-shadow,border-color,translate] duration-200 ease-out hover:shadow-[0_14px_30px_-18px_--alpha(var(--color-forest)/45%)] motion-safe:hover:-translate-y-0.5',
    checked ? 'border-primary ring-1 ring-primary' : 'border-edge hover:border-forest/40')}>
    <div className={cn(tile, 'rounded-none')}>
      {!ready
        ? <p className={cn('m-0 px-4 text-center text-sm font-medium', video.status === 'Failed' && 'text-destructive')} role="status">
          {video.status === 'Failed' ? video.processingError ?? 'Não foi possível preparar este vídeo.' : video.status === 'Uploading' ? 'Enviando o vídeo…' : 'Preparando o vídeo…'}
        </p>
        : playing
          ? <InlinePlayer video={video} withCaptions={!!onCaption} />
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
    </div>

    {/* one bounded column: left to auto, the nowrap assunto line sized the column to its whole text and pushed the title, the menu and "Editar" past the card */}
    <div className="grid min-w-0 flex-1 grid-cols-[minmax(0,1fr)] content-start gap-2 px-4 pt-3.5 pb-3">
      <div className="flex items-start gap-1">
        <div className="-ml-1.5 min-w-0 flex-1" data-write ref={nameField}>
          <InlineText className="text-[1.0625rem] font-extrabold tracking-[-0.01em] text-forest" label={`Nome do vídeo ${video.title}`} onCommit={onRename} value={video.title} />
        </div>
        <input accept="image/png,image/jpeg,image/webp" aria-label={`Miniatura de ${video.title}`} data-write className="sr-only" onChange={event => { const file = event.target.files?.[0]; event.target.value = ''; if (file) onThumbnail(file); }} ref={picker} tabIndex={-1} type="file" />
        {onUploadCaptions && <input accept=".vtt,text/vtt" aria-label={`Legenda em espanhol de ${video.title}`} className="sr-only" onChange={event => { const file = event.target.files?.[0]; event.target.value = ''; if (file) void onUploadCaptions(file).then(state => { if (state) setCaptionState(state); }); }} ref={captionPicker} tabIndex={-1} type="file" />}
        <DropdownMenu modal={false} onOpenChange={open => { if (open && onCaptionsOff && ownVideo) getVideoCaptionState(video.id).then(setCaptionState).catch(() => setCaptionState(null)); }}>
          <DropdownMenuTrigger asChild><Button aria-label={`Mais opções de ${video.title}`} size="icon-sm" variant="ghost"><MoreHorizontal /></Button></DropdownMenuTrigger>
          <DropdownMenuContent>
            <DropdownMenuItem data-write onSelect={() => window.setTimeout(() => nameField.current?.querySelector('input')?.select(), 0)}><Pencil /> Renomear</DropdownMenuItem>
            <DropdownMenuItem data-write onSelect={() => picker.current?.click()}><ImagePlus /> {video.thumbnailUrl ? 'Trocar miniatura' : 'Escolher miniatura'}</DropdownMenuItem>
            {video.thumbnailUrl && <DropdownMenuItem data-write onSelect={() => onThumbnail(null)}><ImageMinus /> Usar um quadro do vídeo</DropdownMenuItem>}
            <CaptionMenuItems captionPicker={captionPicker} captionState={captionState} onCaption={onCaption} onCaptionsOff={onCaptionsOff} onDownloadCaptions={onDownloadCaptions} onDub={onDub} onRecast={onRecast}
              onFront={onFront} onState={setCaptionState} onTranslateCaptions={onTranslateCaptions} onUploadCaptions={onUploadCaptions} video={video} />
            {trainings.length > 0 && <>
              <DropdownMenuSeparator />
              <DropdownMenuLabel>Usado em</DropdownMenuLabel>
              {trainings.map(title => <DropdownMenuItem data-no-translate disabled key={title}>{title}</DropdownMenuItem>)}
            </>}
            <DropdownMenuSeparator />
            <DropdownMenuItem data-write onSelect={onRemove} variant="destructive"><Trash2 /> Excluir</DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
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
      <span className={cn('min-w-0 truncate rounded-full px-2.5 py-0.5 text-xs font-semibold', uses > 0 ? 'bg-accent text-primary' : 'bg-warning-soft text-warning')}>
        {trainings.length === 1 ? `Usado em ${trainings[0]}` : uses > 0 ? `Usado em ${pluralize(uses, 'treinamento', 'treinamentos')}` : 'Ainda não usado em treinamentos'}
      </span>
      <Button aria-label={`Excluir vídeo ${video.title}`} data-write onClick={onRemove} size="icon-sm" title="Excluir vídeo" variant="ghost"><Trash2 /></Button>
    </footer>
  </article>;
}
