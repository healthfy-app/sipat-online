import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';

export function Panel({ className, children }: { className?: string; children: ReactNode }) {
  return <div className={cn('overflow-x-auto rounded-lg bg-card shadow-card', className)}>{children}</div>;
}

/** The place in the ranking; the first three wear a medal. */
export function Place({ position }: { position: number }) {
  const medal = position === 1 ? 'bg-signal text-forest' : position === 2 ? 'bg-[#dfe6e3] text-foreground' : position === 3 ? 'bg-[#f1d9c2] text-[#6b3c12]' : '';
  return <span className={cn('inline-grid min-w-8 place-items-center rounded-full px-2 py-0.5 text-sm font-semibold tabular-nums', medal || 'text-muted-foreground')}>{position}º</span>;
}
