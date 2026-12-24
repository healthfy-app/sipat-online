import { CalendarDays, Check, Film, Lock, Play } from 'lucide-react';
import type { MouseEvent } from 'react';
import { Link } from 'react-router-dom';
import { cn } from '@/lib/utils';
import { BoxCover } from './BoxCover';
import { BoxFooter } from './BoxFooter';
import { countOf, playOnArrival, trainingWords, type Training, type TrainingState } from '@/learning/trainings';

/**
 * The ball on the edge of the cover: it plays the video to watch now, and its ring fills with the videos watched. While
 * the person waits for a day to open there is nothing to play: it is a lock, and the box says when.
 */
function Ball({ state, title, percentage, to, className }: { state: TrainingState; title: string; percentage: number; to: string | null; className?: string }) {
  const done = state === 'done';
  const look = cn('z-20 grid size-14 place-items-center rounded-full text-white shadow-[0_0_0_4px_var(--color-white),0_14px_28px_-10px_--alpha(var(--color-forest-deep)/55%)]',
    done ? 'bg-action' : 'bg-forest-deep', className);
  const face = <>
    <svg aria-hidden="true" className="col-start-1 row-start-1 size-full -rotate-90" fill="none" strokeWidth="5" viewBox="0 0 72 72">
      <circle cx="36" cy="36" r="29" stroke="var(--color-white)" strokeOpacity="0.16" />
      {percentage > 0 && <circle className="motion-safe:animate-ring-draw" cx="36" cy="36" pathLength="100" r="29" stroke={done ? 'var(--color-mint)' : 'var(--color-signal)'}
        strokeDasharray="100" strokeDashoffset={100 - percentage} strokeLinecap="round" />}
    </svg>
    <span aria-hidden="true" className="col-start-1 row-start-1 grid place-items-center">
      {to === null ? <Lock className="size-5" strokeWidth={2.5} />
        : done ? <Check className="size-6" strokeWidth={3} />
          : <Play className="ml-0.5 size-5" fill="currentColor" strokeWidth={0} />}
    </span>
  </>;
  // over the link that is the whole box (the lock lets the tap through to it)
  return to === null ? <span aria-hidden="true" className={cn(look, 'pointer-events-none')}>{face}</span>
    : <Link aria-label={`${done ? 'Assistir de novo' : 'Assistir agora'}: ${title}`} className={cn(look, 'no-underline transition-[scale] duration-200 ease-out active:scale-95 motion-safe:hover:scale-110 focus-visible:outline-3! focus-visible:outline-offset-5! focus-visible:outline-action!')}
      state={playOnArrival} to={to}>{face}</Link>;
}

/** The days of the training, a piece each, filled with what was watched of it: the line above the way in. */
function Steps({ steps, className }: { steps: number[]; className?: string }) {
  return <span aria-hidden="true" className={cn('flex gap-1 *:h-1', className)}>
    {steps.map((step, index) => <span className="relative flex-1 overflow-hidden rounded-full bg-moss-75" key={index}>
      <span className={cn('absolute inset-y-0 left-0 rounded-full', step === 100 ? 'bg-action' : 'bg-gold-148')} style={{ width: `${step}%` }} />
    </span>)}
  </span>;
}

/**
 * A training of the participant, as a box: its cover, where they are in it, when it happens, how much it has, and one
 * way in. The whole box is the link; its ball goes straight to the video. Alone on the page, it opens up and lies on its side where there is room.
 */
export default function TrainingBox({ training, to, playTo, alone = false, eager = false, draw = false, onOpen }: {
  training: Training; to: string;
  /** The company draws prizes at its end, and the person can be in it. */
  draw?: boolean;
  /** The video its ball plays; null while the person waits for a day to open. */
  playTo: string | null;
  alone?: boolean; eager?: boolean;
  onOpen?: (event: MouseEvent<HTMLAnchorElement>) => void;
}) {
  const { state, title, percentage } = training;
  // with every open day watched there is nothing to go on with: it only opens
  const ongoing = state === 'progress' && !training.waiting;
  const { action } = trainingWords[state === 'progress' && !ongoing ? 'soon' : state];
  return <article className={cn(
    'group relative flex h-full min-w-0 flex-col rounded-[1.5rem] bg-white text-forest',
    'shadow-[0_0_0_1px_--alpha(var(--color-forest-deep)/6%),0_2px_4px_--alpha(var(--color-forest-deep)/5%),0_22px_44px_-26px_--alpha(var(--color-forest-deep)/45%)]',
    'transition-[translate,scale,box-shadow] duration-300 ease-out active:scale-[0.99] motion-safe:hover:-translate-y-1.5',
    'hover:shadow-[0_0_0_1px_--alpha(var(--color-forest-deep)/10%),0_4px_8px_--alpha(var(--color-forest-deep)/6%),0_36px_60px_-30px_--alpha(var(--color-forest-deep)/60%)]',
    'has-[h2_a:focus-visible]:outline-3 has-[h2_a:focus-visible]:outline-offset-3 has-[h2_a:focus-visible]:outline-action',
    alone && '@min-[56rem]:flex-row',
  )}>
    <BoxCover alone={alone} draw={draw} eager={eager} training={training} />

    <div className={cn('relative flex min-w-0 flex-1 flex-col', alone && '@min-[56rem]:justify-center')}>
      <Ball className={cn('absolute -top-11 right-5', alone && '@min-[56rem]:top-auto @min-[56rem]:right-auto @min-[56rem]:bottom-8 @min-[56rem]:-left-7')} percentage={percentage} state={state} title={title} to={playTo} />
      <div className={cn('grid flex-1 content-start gap-2 px-5 pt-6 pb-5', alone && '@min-[56rem]:flex-none @min-[56rem]:gap-3 @min-[56rem]:px-14 @min-[56rem]:pt-8')}>
        <h2 className={cn('m-0 text-[1.3125rem] leading-[1.2] font-extrabold tracking-[-0.02em] text-pretty wrap-anywhere', alone && '@min-[56rem]:text-[clamp(1.75rem,3cqi,2.5rem)] @min-[56rem]:tracking-[-0.035em]')}>
          {/* the link is the whole box: it stretches over everything in it */}
          <Link aria-label={`${action}: ${title}`} className="line-clamp-3 text-inherit no-underline outline-none! after:absolute after:inset-0 after:z-10 after:rounded-[1.5rem] after:content-['']"
            onClick={onOpen} title={title.length > 60 ? title : undefined} to={to}><span data-no-translate>{title}</span></Link>
        </h2>
        <div className={cn('grid gap-1 text-[0.875rem] leading-snug font-semibold text-ink-soft tabular-nums', alone && '@min-[56rem]:text-base')}>
          {training.period && <p className="m-0 flex items-center gap-2"><CalendarDays aria-hidden="true" className="size-4 shrink-0 text-action" strokeWidth={2.25} />{training.period}</p>}
          <p className="m-0 flex items-center gap-2"><Film aria-hidden="true" className="size-4 shrink-0 text-action" strokeWidth={2.25} />{training.stats}</p>
        </div>
      </div>

      {alone && <p className="m-0 mb-2.5 hidden px-14 text-base font-bold text-forest tabular-nums @min-[56rem]:block">
        {training.partsDone} de {countOf(training.parts, training.word)} {training.parts === 1 ? 'concluído' : 'concluídos'}
      </p>}
      <Steps className={cn('mx-5', alone && '@min-[56rem]:mx-14 @min-[56rem]:gap-1.5 @min-[56rem]:*:h-2')} steps={training.steps} />
      <BoxFooter action={action} alone={alone} ongoing={ongoing} training={training} />
    </div>
  </article>;
}
