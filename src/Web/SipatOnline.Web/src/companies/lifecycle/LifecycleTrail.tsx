import { AlarmClock, DoorOpen, Hourglass, Lock, ShoppingCart, type LucideIcon } from 'lucide-react';
import { addDays, dayLabel, warningDays } from '@/access/dates';
import { cn } from '@/lib/utils';
import { StageBadge } from './LifecycleMarks';
import { stageLooks } from './lifecycleLook';
import type { Stage } from './lifecycleStage';

type Point = 'bought' | 'waiting' | 'open' | 'soon' | 'closed';

/** The main path of a company, from the purchase to the end of its SIPAT. "Sem prazo" and "Inativa" are off it. */
const path: { stage: Point; label: string; icon: LucideIcon }[] = [
  { stage: 'bought', label: 'Compra', icon: ShoppingCart },
  { stage: 'waiting', label: 'Aguardando liberação', icon: Hourglass },
  { stage: 'open', label: 'Aberta', icon: DoorOpen },
  { stage: 'soon', label: 'Vence em 7 dias', icon: AlarmClock },
  { stage: 'closed', label: 'Encerrada', icon: Lock },
];

/** What a stage off the path is, in a few words, over the dimmed trail. */
const offPath: Partial<Record<Stage, string>> = { noTerm: 'Sem prazo · nunca fecha', inactive: 'Inativa · ninguém entra' };

/**
 * The day each point of the path is reached, only where the page already knows it: the start of the term, when the
 * records say it; the last week, seven days before the last day; and the end, the day after it.
 */
function daysOf(until: string | null | undefined, start: string | null): Partial<Record<Point, string>> {
  if (!until) return {};
  return { open: start ?? undefined, soon: addDays(until, -warningDays), closed: addDays(until, 1) };
}

/**
 * The five points of the path, each with its icon, joined by a line filled in the colour of the current stage up to it.
 * The points passed are soft and filled, the current one is in its colour with a halo, the next ones are outlined.
 */
export default function LifecycleTrail({ stage, until, start }: { stage: Stage; until?: string | null; start: string | null }) {
  const at = path.findIndex(point => point.stage === stage);
  const off = offPath[stage];
  const look = stageLooks[stage];
  const days = off ? {} : daysOf(until, start);
  return <div className="grid gap-5">
    {off && <p className="m-0 flex flex-wrap items-center justify-center gap-x-2.5 gap-y-1 text-[0.8125rem] text-muted-foreground">
      <StageBadge stage={stage}>{off}</StageBadge>fora deste caminho
    </p>}
    <ol aria-label="Caminho da empresa" className={cn('m-0 grid list-none grid-cols-5 p-0', off && 'opacity-40 grayscale')}>
      {path.map((point, index) => {
        const state = at < 0 || index > at ? 'next' : index < at ? 'passed' : 'current';
        const Icon = point.icon;
        const day = days[point.stage];
        return <li aria-current={state === 'current' ? 'step' : undefined} className="relative grid content-start justify-items-center gap-3 text-center" data-state={state} key={point.stage}>
          {/* the line from the point before up to this one: in the colour of the stage where the company already went */}
          {index > 0 && <span aria-hidden="true" className={cn('absolute top-6 right-1/2 h-1 max-sm:top-5 w-full -translate-y-1/2 rounded-full motion-safe:transition-colors motion-safe:duration-300',
            state === 'next' ? 'bg-border' : look.bar)} />}
          <span aria-hidden="true" className={cn('relative z-[1] grid size-12 place-items-center max-sm:size-10 rounded-full motion-safe:transition-[background-color,box-shadow,color] motion-safe:duration-300',
            state === 'current' ? cn('text-white shadow-sm ring-4', look.bar, look.halo)
              : state === 'passed' ? 'bg-muted text-muted-foreground ring-1 ring-border ring-inset' : 'border-2 border-border bg-card text-muted-foreground/60')}>
            <Icon className="size-5 max-sm:size-[18px]" strokeWidth={2.25} />
          </span>
          <span className="grid gap-0.5 px-1">
            <span className={cn('text-sm leading-tight text-balance max-sm:text-[0.8125rem]', state === 'current' ? 'font-semibold text-foreground' : 'font-medium text-muted-foreground')}>
              {point.label}<span className="sr-only">{state === 'current' ? ', etapa atual' : state === 'passed' ? ', já passou' : ''}</span>
            </span>
            {day && <span className="text-xs text-muted-foreground tabular-nums">{dayLabel(day)}</span>}
          </span>
        </li>;
      })}
    </ol>
  </div>;
}
