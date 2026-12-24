import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';

/** What a board says about the last move, on its white card. */
export function GameMessage({ tone = 'neutral', children }: { tone?: 'neutral' | 'good' | 'bad'; children: ReactNode }) {
  return <p aria-live="polite" className={cn('m-0 min-h-6 text-sm font-semibold',
    tone === 'good' && 'text-success', tone === 'bad' && 'text-destructive', tone === 'neutral' && 'text-muted-foreground')} role="status">{children}</p>;
}
