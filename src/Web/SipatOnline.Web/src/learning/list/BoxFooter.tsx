import { ArrowRight } from 'lucide-react';
import { cn } from '@/lib/utils';
import type { Training } from '@/learning/trainings';

/** The foot of a box: the way in, as the whole box leads to it, and how far the person is. */
export function BoxFooter({ training, action, ongoing, alone }: { training: Training; action: string; ongoing: boolean; alone: boolean }) {
  const { state } = training;
  return <div className={cn('mx-5 flex items-center justify-between gap-3 py-4', alone && '@min-[56rem]:mx-14 @min-[56rem]:py-6')}>
    <span aria-hidden="true" className={cn('inline-flex min-h-9.5 items-center gap-1.5 rounded-full px-4 text-[0.875rem] font-extrabold whitespace-nowrap transition-colors duration-200',
      alone && '@min-[56rem]:min-h-11 @min-[56rem]:px-5 @min-[56rem]:text-base',
      ongoing ? 'bg-signal text-forest-deep group-hover:bg-gold-148'
        : state === 'todo' ? 'bg-forest text-white group-hover:bg-action'
          : 'bg-mist-40 text-forest group-hover:bg-forest group-hover:text-white')}>
      {action}
      <ArrowRight className="size-4 transition-[translate] duration-200 ease-out motion-safe:group-hover:translate-x-1" strokeWidth={2.5} />
    </span>
    <span className={cn('min-w-0 text-right text-[0.875rem] leading-tight font-bold text-ink-soft tabular-nums', alone && '@min-[56rem]:text-base')}>{training.standing}</span>
  </div>;
}
