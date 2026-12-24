import { Pencil } from 'lucide-react';
import { ShutDot } from '@/access/ShutMark';
import { cn } from '@/lib/utils';
import { whereItIs } from '@/plans/offers';
import { LockDot } from '@/plans/PlanPieces';
import type { TrainingCardProps } from './TrainingCard';
import { iconAction } from './trainingCardStyles';

/** The pencil: opens the training in the video editor, or says why it does not. */
export default function TrainingCardEdit({ title, label, busy, shut, onEdit, onLocked, onShut }: Pick<TrainingCardProps, 'title' | 'onLocked' | 'onShut'> & {
  label: string; busy: boolean;
  /** The SIPAT's end froze it. */
  shut: boolean;
  onEdit: () => void;
}) {
  return <button aria-label={`${label}: ${title}`} className={cn(iconAction, !onLocked && !shut && 'max-[760px]:hidden', shut && 'opacity-60')} disabled={busy} onClick={() => (shut ? onShut?.() : onLocked ? onLocked('edit') : onEdit())} title={shut ? `${label} (a SIPAT terminou)` : onLocked ? `${label} (${whereItIs('grid')})` : label} type="button"><Pencil aria-hidden="true" />{shut ? <ShutDot /> : onLocked && <LockDot lock="grid" />}</button>;
}
