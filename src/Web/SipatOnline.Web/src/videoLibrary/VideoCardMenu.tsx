import { ImageMinus, ImagePlus, MoreHorizontal, Pencil, Trash2 } from 'lucide-react';
import { useRef, useState, type RefObject } from 'react';
import { Link } from 'react-router-dom';
import { getVideoCaptionState, isExternal, type VideoCaptionState } from '@/api';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { showState, type CaptionActions } from './captionActions';
import CaptionMenuItems from './CaptionMenuItems';
import type { LibraryItem } from './libraryItem';

type Props = {
  item: LibraryItem;
  captions?: CaptionActions;
  /** Where the name of the video is written, for "Renomear" to go to. */
  nameField: RefObject<HTMLDivElement | null>;
  onThumbnail: (image: File | null) => void;
  onRemove: () => void;
};

/** The "⋯" of a card, with the hidden fields its items open. */
export default function VideoCardMenu({ item: { video, trainings }, captions, nameField, onThumbnail, onRemove }: Props) {
  // what the subtitles of the video are, read when its menu opens (the list does not carry it)
  const [captionState, setCaptionState] = useState<VideoCaptionState | null>(null);
  const ownVideo = video.status === 'Ready' && !isExternal(video);
  const captionPicker = useRef<HTMLInputElement>(null);
  const picker = useRef<HTMLInputElement>(null);
  return <>
    <input accept="image/png,image/jpeg,image/webp" aria-label={`Miniatura de ${video.title}`} data-write className="sr-only" onChange={event => { const file = event.target.files?.[0]; event.target.value = ''; if (file) onThumbnail(file); }} ref={picker} tabIndex={-1} type="file" />
    {captions && <input accept=".vtt,text/vtt" aria-label={`Legenda em espanhol de ${video.title}`} className="sr-only" onChange={event => { const file = event.target.files?.[0]; event.target.value = ''; if (file) showState(captions.upload(file), setCaptionState); }} ref={captionPicker} tabIndex={-1} type="file" />}
    <DropdownMenu modal={false} onOpenChange={open => { if (open && captions && ownVideo) getVideoCaptionState(video.id).then(setCaptionState).catch(() => setCaptionState(null)); }}>
      <DropdownMenuTrigger asChild><Button aria-label={`Mais opções de ${video.title}`} size="icon-sm" variant="ghost"><MoreHorizontal /></Button></DropdownMenuTrigger>
      <DropdownMenuContent>
        <DropdownMenuItem data-write onSelect={() => window.setTimeout(() => nameField.current?.querySelector('input')?.select(), 0)}><Pencil /> Renomear</DropdownMenuItem>
        <DropdownMenuItem data-write onSelect={() => picker.current?.click()}><ImagePlus /> {video.thumbnailUrl ? 'Trocar miniatura' : 'Escolher miniatura'}</DropdownMenuItem>
        {video.thumbnailUrl && <DropdownMenuItem data-write onSelect={() => onThumbnail(null)}><ImageMinus /> Usar um quadro do vídeo</DropdownMenuItem>}
        {captions && ownVideo && <CaptionMenuItems captionPicker={captionPicker} captions={captions} captionState={captionState} onState={setCaptionState} videoId={video.id} />}
        {trainings.length > 0 && <>
          <DropdownMenuSeparator />
          <DropdownMenuLabel>Usado em</DropdownMenuLabel>
          {trainings.map(({ id, title }) => <DropdownMenuItem asChild key={id}><Link data-no-translate to={`/admin/treinamentos/${id}`}>{title}</Link></DropdownMenuItem>)}
        </>}
        <DropdownMenuSeparator />
        <DropdownMenuItem data-write onSelect={onRemove} variant="destructive"><Trash2 /> Excluir</DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  </>;
}
