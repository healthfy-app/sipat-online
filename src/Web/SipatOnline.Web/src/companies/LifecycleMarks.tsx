import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';
import { stageLooks } from './lifecycleLook';
import type { Stage } from './lifecycleStage';

/** The stage in a word and a dot of its colour, never by the colour alone; other words when the stage needs saying more. */
export function StageBadge({ stage, className, children }: { stage: Stage; className?: string; children?: ReactNode }) {
  const look = stageLooks[stage];
  return <span className={cn('inline-flex w-fit items-center gap-1.5 whitespace-nowrap rounded-full px-2 py-0.5 text-xs font-semibold ring-1 ring-inset', look.badge, className)}>
    <span aria-hidden="true" className={cn('size-1.5 rounded-full', look.bar)} />{children ?? look.name}
  </span>;
}

export const renewalsText = (count: number) => (count === 1 ? 'renovou 1 vez' : `renovou ${count} vezes`);

/** Another SIPAT of the company waits for the operation in Pendentes. */
export function RenewalWaitingMark({ className }: { className?: string }) {
  return <span className={cn('inline-flex w-fit shrink-0 items-center whitespace-nowrap rounded-full bg-amber-50 px-1.5 py-px text-[0.6875rem] font-semibold text-amber-800 ring-1 ring-inset ring-amber-200', className)}>renovação aguardando</span>;
}
