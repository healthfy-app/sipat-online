import { Flag, MoreHorizontal, Trash2 } from 'lucide-react';
import type { VideoComment } from '@/api';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { boxMenu } from '@/learning/box';

/** The "..." of a comment: who wrote it (or who moderates) removes it; anyone else reports it. */
export function CommentOptions({ item, moderates, reported, onAsk }: {
  item: VideoComment;
  moderates: boolean;
  reported: 'sent' | 'hidden' | null;
  onAsk: (asking: 'remove' | 'report') => void;
}) {
  return (
    <DropdownMenu modal={false}>
      <DropdownMenuTrigger asChild>
        <button aria-label={`Opções do comentário de ${item.mine ? 'você' : item.author}`}
          className="m-0 grid size-9 min-h-9! shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-muted-foreground transition-colors hover:bg-secondary hover:text-foreground data-[state=open]:bg-secondary" type="button">
          <MoreHorizontal aria-hidden="true" className="size-4.5" />
        </button>
      </DropdownMenuTrigger>
      <DropdownMenuContent className={boxMenu}>
        {(item.mine || moderates) && <DropdownMenuItem onSelect={() => onAsk('remove')} variant="destructive"><Trash2 aria-hidden="true" />{item.mine ? 'Apagar' : 'Remover'}</DropdownMenuItem>}
        {!item.mine && reported === null && <DropdownMenuItem onSelect={() => onAsk('report')}><Flag aria-hidden="true" />Denunciar</DropdownMenuItem>}
        {!item.mine && reported === 'sent' && <DropdownMenuItem disabled><Flag aria-hidden="true" />Denúncia enviada</DropdownMenuItem>}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
