import { Archive, ImageOff, MoreHorizontal, Trash2, Volume2, VolumeX } from 'lucide-react';
import type { ModeratedComment } from '@/api';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import type { moderationOf } from './moderationRules';

/** The "..." of a comment: remove it, silence who wrote it, take their picture down, close the case. */
export function ModeratedCommentMenu({ item, may, busy, onRemove, onMute, onPicture, onRelease }: {
  item: ModeratedComment;
  may: ReturnType<typeof moderationOf>;
  busy: boolean;
  onRemove: () => void;
  onMute: () => void;
  onPicture: () => void;
  onRelease: () => void;
}) {
  return (
    <DropdownMenu modal={false}>
      <DropdownMenuTrigger asChild>
        <Button aria-label={`Opções do comentário de ${item.mine ? 'você' : item.author}`} className="-my-1 rounded-full" disabled={busy} size="icon-sm" variant="ghost"><MoreHorizontal aria-hidden="true" /></Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent>
        {may.removable && <DropdownMenuItem onSelect={onRemove} variant="destructive"><Trash2 aria-hidden="true" />{item.mine ? 'Apagar' : 'Remover'}</DropdownMenuItem>}
        {may.person && <DropdownMenuItem onSelect={onMute}>
          {item.muted ? <><Volume2 aria-hidden="true" />Liberar para escrever</> : <><VolumeX aria-hidden="true" />Silenciar a pessoa</>}
        </DropdownMenuItem>}
        {may.person && item.picture && <DropdownMenuItem onSelect={onPicture}><ImageOff aria-hidden="true" />Remover a foto</DropdownMenuItem>}
        {may.release && <DropdownMenuItem onSelect={onRelease}><Archive aria-hidden="true" />Encerrar o caso</DropdownMenuItem>}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
