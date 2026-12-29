import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';

type Tone = 'neutral' | 'good' | 'bad';
const onCard: Record<Tone, string> = { good: 'text-success', bad: 'text-destructive', neutral: 'text-muted-foreground' };
const onGreen: Record<Tone, string> = { good: 'text-mint', bad: 'text-coral-162', neutral: 'text-white/85' };

/** What a board says about the last move: on its white card, or straight on the green stage. */
export function GameMessage({ tone = 'neutral', onStage = false, children }: { tone?: Tone; onStage?: boolean; children: ReactNode }) {
  return <p aria-live="polite" className={cn('m-0 min-h-6 font-semibold', onStage ? 'text-base' : 'text-sm', (onStage ? onGreen : onCard)[tone])} role="status">{children}</p>;
}
