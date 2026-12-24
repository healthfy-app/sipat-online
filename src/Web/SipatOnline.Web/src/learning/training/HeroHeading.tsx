import { CalendarDays, Film } from 'lucide-react';
import { cn } from '@/lib/utils';
import { coverOf } from '@/learning/coverTravel';
import { StatePill } from '@/learning/StatePill';
import TrainingCover from '@/learning/TrainingCover';
import type { Training } from '@/learning/trainings';

/** The cover of the training with its state, its name and when it happens. */
export function HeroHeading({ training }: { training: Training }) {
  const { state } = training;
  return <>
  {/* on a phone the name has the whole width, under the cover */}
  <div className="flex min-w-0 items-center gap-6 max-[1100px]:gap-5 max-[560px]:grid max-[560px]:w-full max-[560px]:grid-cols-[auto_minmax(0,1fr)] max-[560px]:gap-x-3.5 max-[560px]:gap-y-3">
    <span className="block aspect-video w-44 shrink-0 overflow-hidden rounded-2xl bg-forest shadow-[0_18px_36px_-16px_rgb(0_0_0/70%),0_0_0_1px_rgb(255_255_255/14%)] max-[1100px]:w-40 max-[560px]:w-28 max-[560px]:rounded-xl"
      data-cover={training.id} style={coverOf(training.id)}>
      <TrainingCover cover={training.cover} eager id={training.id} title={training.title} />
    </span>
    <div className="grid min-w-0 gap-2 max-[560px]:contents">
      <StatePill state={state} />
      <h1 className={cn('m-0 font-extrabold tracking-[-0.035em] text-balance text-white wrap-anywhere max-[560px]:col-span-2',
        training.title.length > 60 ? 'text-[clamp(1.25rem,2vw,1.75rem)] leading-[1.2]' : 'text-[clamp(1.5rem,2.5vw,2.125rem)] leading-[1.1]')} data-no-translate id="training-title">{training.title}</h1>
      <Facts className="max-[560px]:col-span-2 max-[560px]:-mt-1" training={training} />
    </div>
  </div>
  </>;
}

/** When it happens and how much it has. */
function Facts({ training, className }: { training: Training; className?: string }) {
  return <div className={cn('flex flex-wrap gap-x-5 gap-y-1 text-[0.9375rem] leading-snug font-semibold text-white/80 tabular-nums max-[560px]:text-[0.875rem]', className)}>
    {training.period && <span className="inline-flex items-center gap-2"><CalendarDays aria-hidden="true" className="size-4 shrink-0 text-mint" strokeWidth={2.25} />{training.period}</span>}
    <span className="inline-flex items-center gap-2"><Film aria-hidden="true" className="size-4 shrink-0 text-mint" strokeWidth={2.25} />{training.stats}</span>
  </div>;
}
