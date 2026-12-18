import { useDraggable } from '@dnd-kit/core';
import { cn } from '@/lib/utils';
import CompanyAvatar from './CompanyAvatar';
import { stageLooks, termOf, type LifeCompany } from './lifecycleLook';
import type { Stage } from './lifecycleStage';

/** The stage in a word and a dot of its colour, never by the colour alone. */
export function StageBadge({ stage, className }: { stage: Stage; className?: string }) {
  const look = stageLooks[stage];
  return <span className={cn('inline-flex w-fit items-center gap-1.5 whitespace-nowrap rounded-full px-2 py-0.5 text-xs font-semibold ring-1 ring-inset', look.badge, className)}>
    <span aria-hidden="true" className={cn('size-1.5 rounded-full', look.bar)} />{look.name}
  </span>;
}

export const renewalsText = (count: number) => (count === 1 ? 'renovou 1 vez' : `renovou ${count} vezes`);

/** How many times the company was opened again; nothing for one that never was. */
export function RenewalsMark({ count, className }: { count: number; className?: string }) {
  if (count <= 0) return null;
  return <span className={cn('inline-flex shrink-0 items-center rounded-full bg-muted px-1.5 py-px text-[0.6875rem] font-semibold tabular-nums text-muted-foreground', className)} title={`A empresa ${renewalsText(count)}`}>
    <span aria-hidden="true">↻ {count}</span><span className="sr-only">, {renewalsText(count)}</span>
  </span>;
}

/** Another SIPAT of the company waits for the operation in Pendentes. */
export function RenewalWaitingMark({ className }: { className?: string }) {
  return <span className={cn('inline-flex w-fit shrink-0 items-center whitespace-nowrap rounded-full bg-amber-50 px-1.5 py-px text-[0.6875rem] font-semibold text-amber-800 ring-1 ring-inset ring-amber-200', className)}>renovação aguardando</span>;
}

/** What a card shows: the logo or the initials, the name, until when it is open, its renewals, and a renewal that waits. */
export function CardFace({ life, className }: { life: LifeCompany; className?: string }) {
  const { company } = life;
  return <span className={cn('flex w-full min-w-0 items-center gap-2.5 rounded-lg border border-border bg-card p-2 text-left shadow-[0_1px_2px_rgb(14_42_34/6%)]', className)}>
    <CompanyAvatar className="size-8 text-xs" logo={company.logoReference} name={company.name} />
    <span className="grid min-w-0 flex-1 leading-tight">
      <span className="truncate text-[0.8125rem] font-semibold text-foreground">{company.name}</span>
      <span className="truncate text-xs text-muted-foreground">{termOf(company)}</span>
      {life.renewalWaiting && <RenewalWaitingMark className="mt-1" />}
    </span>
    <RenewalsMark count={company.renewals ?? 0} />
  </span>;
}

/**
 * A company inside its box. The mouse (or a finger held a moment) carries it to another box; a click, Enter or Space opens
 * its summary, where the same moves are in "Mover para…".
 */
export function LifecycleCard({ life, movable, onOpen }: { life: LifeCompany; movable: boolean; onOpen: (life: LifeCompany) => void }) {
  const { setNodeRef, listeners, isDragging } = useDraggable({ id: life.company.id, data: { life }, disabled: !movable });
  return <li className="min-w-0">
    <button aria-label={`${life.company.name}: ${stageLooks[life.stage].name}, ${termOf(life.company)}${life.renewalWaiting ? ', renovação aguardando' : ''}. Abrir o resumo`}
      className={cn('m-0 block w-full min-w-0 cursor-pointer rounded-lg border-0 bg-transparent p-0 text-left transition-[transform,box-shadow,opacity] duration-150 ease-out focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
        'hover:[&>span]:shadow-card motion-safe:hover:-translate-y-0.5', movable && 'cursor-grab active:cursor-grabbing', isDragging && 'opacity-40')}
      onClick={() => onOpen(life)} ref={setNodeRef} type="button" {...listeners}>
      <CardFace life={life} />
    </button>
  </li>;
}
