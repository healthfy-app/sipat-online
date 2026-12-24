import { Building2, CalendarDays, CircleSlash, Copy, Ellipsis, Film, ImagePlus, Link2, Lock, Pencil, RotateCcw, Send, Trash2, Users } from 'lucide-react';
import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { Badge } from '@/components/ui/badge';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { cn } from '@/lib/utils';
import { ShutDot, ShutIcon } from '@/access/ShutMark';
import { LockDot, LockTag } from '@/plans/PlanPieces';
import { whereItIs } from '@/plans/offers';

const iconAction = 'relative grid size-9 min-h-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-muted-foreground transition-colors hover:bg-muted hover:text-foreground disabled:cursor-default disabled:opacity-40 data-[state=open]:bg-muted [&_svg]:size-4';

/** What the end of the SIPAT can freeze on a card (a copy is the one thing that stays free). */
export type Shut = 'edit' | 'duplicate' | 'cover' | 'publish' | 'end' | 'reactivate' | 'delete';

interface TrainingCardProps {
  title: string;
  /** Where it stands, over the cover. */
  phase: { text: string; variant: 'default' | 'success' | 'warning' | 'neutral' | 'outline' };
  cover: string | null;
  /** Whose it is, in the operation's list: a company's name, or "Template". */
  owner?: ReactNode;
  /** "24/11 a 27/11"; absent when it has no dates (a template). */
  period?: string | null;
  /** "5 dias · 10 vídeos · 51 min". */
  stats: string;
  /** Who it is for ("Empresa inteira" too), in a company that has units to tell apart. */
  audience?: ReactNode;
  /** Ended: the card goes quiet, and keeps its actions. */
  ended?: boolean;
  /** Out for the participants right now. */
  live?: boolean;
  busy?: boolean;
  /** The days of the training: where the card and "Abrir" lead. */
  openTo: string;
  onEdit?: () => void;
  editLabel?: string;
  onShare?: () => void;
  onDuplicate?: () => void;
  duplicateLabel?: string;
  onCover?: (image: File) => void;
  onPublish?: () => void;
  onEnd?: () => void;
  onReactivate?: () => void;
  onDelete?: () => void;
  /** The plan holds these back: they show with a lock, and call it instead of doing anything. */
  onLocked?: (what: 'edit' | 'duplicate' | 'cover' | 'stage') => void;
  /** The SIPAT's end froze these: they show a gray lock and, clicked, call `onShut` to say why. */
  shut?: ReadonlySet<Shut>;
  onShut?: () => void;
  /** More to say under the stats (a category, a mark). */
  children?: ReactNode;
}

/**
 * A training in a list, the same in the operation's Conteúdos and in a company's: the cover with where it stands, its
 * period and how much it has. The card opens its days; the pencil opens it in the video editor; the menu holds what
 * changes where it stands (publish, end, bring back) and deleting.
 */
export default function TrainingCard({
  title, phase, cover, owner, period, stats, audience, ended = false, live = false, busy = false, openTo,
  onEdit, editLabel = 'Editar treinamento', onShare, onDuplicate, duplicateLabel = 'Duplicar', onCover, onPublish, onEnd, onReactivate, onDelete, onLocked, shut, onShut, children,
}: TrainingCardProps) {
  const hasMenu = !!(onPublish || onEnd || onReactivate || onDelete);
  // what changes where it stands, or the upgrade that has it
  const stage = (action: () => void) => (onLocked ? () => onLocked('stage') : action);
  const isShut = (what: Shut) => !!shut?.has(what);
  /** A menu line: frozen (says why), held by the plan (the upgrade) or free. */
  const line = (what: Shut, action: () => void) => (isShut(what) ? () => onShut?.() : stage(action));
  const mark = (what: Shut) => (isShut(what) ? <ShutIcon className="ml-auto" /> : tag);
  const tag = onLocked && <LockTag className="ml-auto" compact lock="stage" />;
  return <div className={cn('group relative flex h-full min-w-0 flex-col overflow-hidden rounded-[1.25rem] border bg-card shadow-[0_1px_2px_--alpha(var(--color-forest)/5%)] transition-[box-shadow,transform,border-color] duration-200 ease-out hover:-translate-y-1 hover:border-forest hover:shadow-[0_18px_34px_-18px_--alpha(var(--color-forest)/50%)] motion-reduce:hover:translate-y-0',
    ended ? 'border-dashed border-border bg-muted/40' : live ? 'border-primary/40' : 'border-edge')}>
    <Link aria-label={`Abrir ${title}`} className={cn('flex flex-1 flex-col text-foreground no-underline', ended && 'opacity-70 grayscale')} to={openTo}>
      <div className="relative aspect-video overflow-hidden bg-forest after:pointer-events-none after:absolute after:inset-x-0 after:bottom-0 after:h-1/3 after:bg-gradient-to-t after:from-forest-deep/45 after:to-transparent after:content-['']">
        {cover
          ? <img alt="" className="block size-full object-cover transition-transform duration-500 ease-out group-hover:scale-[1.03] motion-reduce:group-hover:scale-100" decoding="async" loading="lazy" src={cover} />
          // no photo yet: the name on the training's own color, instead of a stock picture that is the same on every card
          : <span aria-hidden="true" className="grid size-full place-items-center px-6 text-center text-xl leading-tight font-extrabold tracking-[-0.01em] text-white/90"><span className="line-clamp-3" data-no-translate>{title}</span></span>}
        <Badge className="absolute left-3 top-3 z-10" variant={phase.variant}>{phase.text}</Badge>
      </div>
      <div className="grid flex-1 content-start gap-1.5 px-5 pb-3 pt-4">
        {owner && <span className="inline-flex w-fit items-center gap-1 rounded-[0.3125rem] bg-accent px-1.5 text-[0.6875rem] font-bold text-primary"><Building2 aria-hidden="true" className="size-3" />{owner}</span>}
        <h3 className="m-0 line-clamp-2 min-h-[2.7em] text-[1.0625rem] font-extrabold leading-[1.3] tracking-[-0.01em] text-forest" data-no-translate>{title}</h3>
        {period && <p className="m-0 flex items-center gap-1.5 text-[0.8125rem] tabular-nums text-muted-foreground">
          <CalendarDays aria-hidden="true" className="size-4" />{period}
        </p>}
        <p className="m-0 flex items-center gap-1.5 text-[0.8125rem] tabular-nums text-muted-foreground">
          <Film aria-hidden="true" className="size-4" />{stats}
        </p>
        {audience && <p className="m-0 flex items-start gap-1.5 text-[0.8125rem] font-medium text-primary">
          <Users aria-hidden="true" className="mt-px size-4 shrink-0" /><span className="line-clamp-2">{audience}</span>
        </p>}
        {children}
      </div>
    </Link>
    {/* the cover is changed right on the card: a quiet button over the picture, in view on the card under the pointer */}
    {isShut('cover') && onCover && <button aria-label={`${cover ? 'Trocar' : 'Adicionar'} capa de ${title}, bloqueado: a SIPAT terminou`} className={cn('absolute top-3 right-3 z-10 m-0 inline-flex min-h-8 cursor-pointer items-center gap-1.5 rounded-full border-0 bg-black/55 px-3 text-xs font-semibold text-white/80 backdrop-blur-sm transition-opacity hover:bg-black/75 focus-visible:opacity-100 group-hover:opacity-100 max-[760px]:opacity-100', cover ? 'opacity-0' : 'opacity-100')} onClick={() => onShut?.()} type="button">
      <Lock aria-hidden="true" className="size-3.5" /> {cover ? 'Trocar capa' : 'Adicionar capa'}
    </button>}
    {onLocked && !isShut('cover') && <button aria-label={`${cover ? 'Trocar' : 'Adicionar'} capa de ${title}, disponível ${whereItIs('cover')}`} className={cn('absolute top-3 right-3 z-10 m-0 inline-flex min-h-8 cursor-pointer items-center gap-1.5 rounded-full border-0 bg-black/55 px-3 text-xs font-semibold text-white backdrop-blur-sm transition-opacity hover:bg-black/75 focus-visible:opacity-100 group-hover:opacity-100 max-[760px]:opacity-100',
      cover ? 'opacity-0' : 'opacity-100')} onClick={() => onLocked('cover')} type="button">
      <Lock aria-hidden="true" className="size-3.5 text-signal" /> {cover ? 'Trocar capa' : 'Adicionar capa'}
    </button>}
    {onCover && !onLocked && !isShut('cover') && <label className={cn('absolute top-3 right-3 z-10 m-0 inline-flex min-h-8 cursor-pointer items-center gap-1.5 rounded-full bg-black/55 px-3 text-xs font-semibold text-white backdrop-blur-sm transition-opacity hover:bg-black/75 focus-within:opacity-100 group-hover:opacity-100 max-[760px]:opacity-100',
      cover ? 'opacity-0' : 'opacity-100', busy && 'pointer-events-none opacity-50')}>
      <ImagePlus aria-hidden="true" className="size-3.5" /> {cover ? 'Trocar capa' : 'Adicionar capa'}
      <input accept="image/png,image/jpeg,image/webp" aria-label={`Capa de ${title}`} className="sr-only"
        onChange={input => { const file = input.target.files?.[0]; input.target.value = ''; if (file) onCover(file); }} type="file" />
    </label>}
    <footer className="mt-1 flex items-center gap-1 border-t border-edge px-4 py-3">
      <Link aria-hidden="true" className="mr-auto inline-block whitespace-nowrap rounded-full bg-forest px-3.5 py-1.5 text-[0.8125rem] font-bold text-white no-underline transition-colors hover:bg-action" tabIndex={-1} to={openTo}>Abrir →</Link>
      {onEdit && <button aria-label={`${editLabel}: ${title}`} className={cn(iconAction, !onLocked && !isShut('edit') && 'max-[760px]:hidden', isShut('edit') && 'opacity-60')} disabled={busy} onClick={() => (isShut('edit') ? onShut?.() : onLocked ? onLocked('edit') : onEdit())} title={isShut('edit') ? `${editLabel} (a SIPAT terminou)` : onLocked ? `${editLabel} (${whereItIs('grid')})` : editLabel} type="button"><Pencil aria-hidden="true" />{isShut('edit') ? <ShutDot /> : onLocked && <LockDot lock="grid" />}</button>}
      {onShare && <button aria-label={`Copiar o link de ${title}`} className={iconAction} disabled={busy} onClick={onShare} title="Copiar link para os participantes" type="button"><Link2 aria-hidden="true" /></button>}
      {onDuplicate && <button aria-label={`${duplicateLabel}${duplicateLabel === 'Duplicar' ? '' : ':'} ${title}`} className={cn(iconAction, isShut('duplicate') && 'opacity-60')} disabled={busy} onClick={() => (isShut('duplicate') ? onShut?.() : onLocked ? onLocked('duplicate') : onDuplicate())} title={isShut('duplicate') ? `${duplicateLabel} (a SIPAT terminou)` : onLocked ? `${duplicateLabel} (${whereItIs('duplicate')})` : duplicateLabel} type="button"><Copy aria-hidden="true" />{isShut('duplicate') ? <ShutDot /> : onLocked && <LockDot lock="duplicate" />}</button>}
      {hasMenu && <DropdownMenu modal={false}>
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
      </DropdownMenu>}
    </footer>
  </div>;
}
