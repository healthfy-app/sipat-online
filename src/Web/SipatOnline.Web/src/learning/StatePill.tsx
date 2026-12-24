import { CalendarDays, Check } from 'lucide-react';
import { cn } from '@/lib/utils';
import { trainingWords, type TrainingState } from './trainings';

const pillLook: Record<TrainingState, string> = {
  progress: 'bg-signal text-forest-deep',
  todo: 'bg-white text-forest',
  done: 'bg-action text-white',
  soon: 'bg-forest-deep/85 text-white ring-1 ring-inset ring-white/20',
  ended: 'bg-forest-deep/85 text-white ring-1 ring-inset ring-white/20',
};

/** Where the person is in a training, in words. */
export function StatePill({ state, className }: { state: TrainingState; className?: string }) {
  return <span className={cn('inline-flex min-h-7 w-fit items-center gap-1.5 rounded-full px-3 text-[0.8125rem] leading-none font-extrabold whitespace-nowrap', pillLook[state], className)}>
    {state === 'done' && <Check aria-hidden="true" className="size-3.5" strokeWidth={3.5} />}
    {state === 'soon' && <CalendarDays aria-hidden="true" className="size-3.5" strokeWidth={2.5} />}
    {trainingWords[state].state}
  </span>;
}
