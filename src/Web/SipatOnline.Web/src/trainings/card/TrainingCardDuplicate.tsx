import { Copy } from 'lucide-react';
import { ShutDot } from '@/access/ShutMark';
import { cn } from '@/lib/utils';
import { whereItIs } from '@/plans/offers';
import { LockDot } from '@/plans/PlanPieces';
import type { TrainingCardProps } from './TrainingCard';
import { iconAction } from './trainingCardStyles';

/** A copy of the training, or why it is not offered. */
export default function TrainingCardDuplicate({ title, label, busy, shut, onDuplicate, onLocked, onShut }: Pick<TrainingCardProps, 'title' | 'onLocked' | 'onShut'> & {
  label: string; busy: boolean;
  /** The SIPAT's end froze it. */
  shut: boolean;
  onDuplicate: () => void;
}) {
  return <button aria-label={`${label}${label === 'Duplicar' ? '' : ':'} ${title}`} className={cn(iconAction, shut && 'opacity-60')} disabled={busy} onClick={() => (shut ? onShut?.() : onLocked ? onLocked('duplicate') : onDuplicate())} title={shut ? `${label} (a SIPAT terminou)` : onLocked ? `${label} (${whereItIs('duplicate')})` : label} type="button"><Copy aria-hidden="true" />{shut ? <ShutDot /> : onLocked && <LockDot lock="duplicate" />}</button>;
}
