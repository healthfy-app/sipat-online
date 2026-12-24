import { Link2 } from 'lucide-react';
import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { cn } from '@/lib/utils';
import TrainingCardCover from './TrainingCardCover';
import TrainingCardDuplicate from './TrainingCardDuplicate';
import TrainingCardEdit from './TrainingCardEdit';
import TrainingCardFace from './TrainingCardFace';
import TrainingCardMenu from './TrainingCardMenu';
import { iconAction } from './trainingCardStyles';

/** What the end of the SIPAT can freeze on a card (a copy is the one thing that stays free). */
export type Shut = 'edit' | 'duplicate' | 'cover' | 'publish' | 'end' | 'reactivate' | 'delete';

export interface TrainingCardProps {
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
  const isShut = (what: Shut) => !!shut?.has(what);
  return <div className={cn('group relative flex h-full min-w-0 flex-col overflow-hidden rounded-[1.25rem] border bg-card shadow-[0_1px_2px_--alpha(var(--color-forest)/5%)] transition-[box-shadow,transform,border-color] duration-200 ease-out hover:-translate-y-1 hover:border-forest hover:shadow-[0_18px_34px_-18px_--alpha(var(--color-forest)/50%)] motion-reduce:hover:translate-y-0',
    ended ? 'border-dashed border-border bg-muted/40' : live ? 'border-primary/40' : 'border-edge')}>
    <TrainingCardFace audience={audience} cover={cover} ended={ended} openTo={openTo} owner={owner} period={period} phase={phase} stats={stats} title={title}>{children}</TrainingCardFace>
    <TrainingCardCover busy={busy} cover={cover} onCover={onCover} onLocked={onLocked} onShut={onShut} shut={isShut('cover')} title={title} />
    <footer className="mt-1 flex items-center gap-1 border-t border-edge px-4 py-3">
      <Link aria-hidden="true" className="mr-auto inline-block whitespace-nowrap rounded-full bg-forest px-3.5 py-1.5 text-[0.8125rem] font-bold text-white no-underline transition-colors hover:bg-action" tabIndex={-1} to={openTo}>Abrir →</Link>
      {onEdit && <TrainingCardEdit busy={busy} label={editLabel} onEdit={onEdit} onLocked={onLocked} onShut={onShut} shut={isShut('edit')} title={title} />}
      {onShare && <button aria-label={`Copiar o link de ${title}`} className={iconAction} disabled={busy} onClick={onShare} title="Copiar link para os participantes" type="button"><Link2 aria-hidden="true" /></button>}
      {onDuplicate && <TrainingCardDuplicate busy={busy} label={duplicateLabel} onDuplicate={onDuplicate} onLocked={onLocked} onShut={onShut} shut={isShut('duplicate')} title={title} />}
      {hasMenu && <TrainingCardMenu busy={busy} onDelete={onDelete} onEnd={onEnd} onLocked={onLocked} onPublish={onPublish} onReactivate={onReactivate} onShut={onShut} shut={shut} title={title} />}
    </footer>
  </div>;
}
