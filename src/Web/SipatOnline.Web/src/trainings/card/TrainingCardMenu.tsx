import { CircleSlash, Ellipsis, RotateCcw, Send, Trash2 } from 'lucide-react';
import { ShutIcon } from '@/access/ShutMark';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { LockTag } from '@/plans/PlanPieces';
import type { Shut, TrainingCardProps } from './TrainingCard';
import { iconAction } from './trainingCardStyles';

/** What changes where the training stands (publish, end, bring back), and deleting it. */
export default function TrainingCardMenu({ title, busy, shut, onPublish, onEnd, onReactivate, onDelete, onLocked, onShut }: Pick<TrainingCardProps,
  'title' | 'shut' | 'onPublish' | 'onEnd' | 'onReactivate' | 'onDelete' | 'onLocked' | 'onShut'> & { busy: boolean }) {
  // what changes where it stands, or the upgrade that has it
  const stage = (action: () => void) => (onLocked ? () => onLocked('stage') : action);
  const isShut = (what: Shut) => !!shut?.has(what);
  /** A menu line: frozen (says why), held by the plan (the upgrade) or free. */
  const line = (what: Shut, action: () => void) => (isShut(what) ? () => onShut?.() : stage(action));
  const mark = (what: Shut) => (isShut(what) ? <ShutIcon className="ml-auto" /> : tag);
  const tag = onLocked && <LockTag className="ml-auto" compact lock="stage" />;
  return <DropdownMenu modal={false}>
    <DropdownMenuTrigger asChild>
      <button aria-label={`Mais ações de ${title}`} className={iconAction} disabled={busy} title="Mais ações" type="button"><Ellipsis aria-hidden="true" /></button>
    </DropdownMenuTrigger>
    <DropdownMenuContent>
      {onPublish && <DropdownMenuItem onSelect={line('publish', onPublish)}><Send aria-hidden="true" /> Publicar {mark('publish')}</DropdownMenuItem>}
      {onReactivate && <DropdownMenuItem onSelect={line('reactivate', onReactivate)}><RotateCcw aria-hidden="true" /> Reativar {mark('reactivate')}</DropdownMenuItem>}
      {onEnd && <DropdownMenuItem onSelect={line('end', onEnd)}><CircleSlash aria-hidden="true" /> Encerrar {mark('end')}</DropdownMenuItem>}
      {onDelete && (onPublish || onReactivate || onEnd) && <DropdownMenuSeparator />}
      {onDelete && <DropdownMenuItem onSelect={line('delete', onDelete)} variant="destructive"><Trash2 aria-hidden="true" /> Excluir {mark('delete')}</DropdownMenuItem>}
    </DropdownMenuContent>
  </DropdownMenu>;
}
