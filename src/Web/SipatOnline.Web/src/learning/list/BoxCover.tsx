import { Gift } from 'lucide-react';
import { cn } from '@/lib/utils';
import { coverOf } from '@/learning/coverTravel';
import { StatePill } from '@/learning/StatePill';
import TrainingCover from '@/learning/TrainingCover';
import type { Training } from '@/learning/trainings';

/** The cover of a box, with where the person is in the training and whether it has a prize draw. */
export function BoxCover({ training, alone, eager, draw }: { training: Training; alone: boolean; eager: boolean; draw: boolean }) {
  const { state, title } = training;
  return <div className={cn('relative aspect-video shrink-0 overflow-hidden rounded-t-[inherit] bg-forest after:pointer-events-none after:absolute after:inset-0 after:rounded-[inherit] after:shadow-[inset_0_1px_0_rgb(255_255_255/22%)] after:content-[\'\']',
    alone && '@min-[56rem]:w-[56%] @min-[56rem]:rounded-l-[inherit] @min-[56rem]:rounded-tr-none')}
    data-cover={training.id} style={coverOf(training.id)}>
    <TrainingCover className="transition-[scale] duration-700 ease-out motion-safe:group-hover:scale-[1.045]" cover={training.cover} eager={eager} id={training.id} title={title} />
    {/* the covers come in any color: a little shade at both ends keeps what is over them readable */}
    <span aria-hidden="true" className="pointer-events-none absolute inset-0 bg-linear-to-b from-forest-deep/35 via-transparent via-40% to-forest-deep/30" />
    <StatePill className="absolute top-4 left-4 shadow-[0_6px_16px_-6px_--alpha(var(--color-forest-deep)/60%)]" state={state} />
    {draw && <span className="absolute top-4 right-4 inline-flex min-h-7 items-center gap-1.5 rounded-full bg-signal px-3 text-[0.8125rem] leading-none font-extrabold whitespace-nowrap text-forest-deep shadow-[0_6px_16px_-6px_--alpha(var(--color-forest-deep)/60%)]">
      <Gift aria-hidden="true" className="size-3.5" strokeWidth={2.5} />Vale sorteio
    </span>}
  </div>;
}
