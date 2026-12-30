import { ArrowLeft, ArrowRight, Check, Lock } from 'lucide-react';
import type { LearningLessonProgress } from '@/api';
import { cn } from '@/lib/utils';
import { extraLabel, type DayStanding } from './dayLessons';
import { dayRing } from './dayStyles';
import { useJustDone } from './useJustDone';

/*
 * The pieces of the day the participant watches, as they look on the screen. They only show what they are given:
 * the participant's page feeds them from the server, and the training's preview from the board being built.
 */

// the "!" beats the participant's "font: inherit" and the 44px minimum of every button
const control = cn('group/control inline-flex min-h-12 cursor-pointer items-center justify-center gap-2 rounded-[12px] border border-solid px-[1.1rem] py-0 text-[1rem]! font-bold!',
  'transition-[background-color,border-color,opacity] duration-160 ease-[ease] disabled:cursor-default disabled:opacity-40 motion-safe:not-disabled:active:[transform:scale(0.97)]', dayRing);
// on a phone one slim row: a round back arrow, the status as quiet text, a compact "Próximo"
const backControl = 'border-white/22 bg-white/6 text-white not-disabled:hover:border-white/55 not-disabled:hover:bg-white/12 max-[641px]:min-h-9! max-[641px]:w-9 max-[641px]:rounded-full max-[641px]:border-white/16 max-[641px]:bg-transparent max-[641px]:p-0';
const nextControl = 'border-signal bg-signal text-forest not-disabled:hover:border-white not-disabled:hover:bg-gold-94 max-[641px]:min-h-9! max-[641px]:rounded-full max-[641px]:gap-1.5 max-[641px]:pr-3 max-[641px]:pl-3.5 max-[641px]:text-[0.875rem]!';
const controlArrow = 'size-[1.2rem] transition-[transform] duration-200 ease-out max-[641px]:size-[1.05rem]';
const status = 'inline-flex min-h-9 items-center justify-center gap-[0.45rem] justify-self-center rounded-full bg-white/8 px-[0.9rem] py-0 text-center text-[0.9375rem] font-semibold text-white/85 max-[641px]:min-h-0 max-[641px]:bg-transparent max-[641px]:p-0 max-[641px]:text-[0.8125rem] max-[641px]:text-white/65';
const completeStatus = 'bg-mint font-extrabold text-forest motion-safe:animate-day-status max-[641px]:bg-transparent max-[641px]:text-mint';
const liveStatus = "relative after:absolute after:right-0 after:bottom-[-0.45rem] after:left-0 after:h-[2px] after:origin-left after:rounded-full after:bg-signal after:content-[''] motion-safe:after:animate-brand-line motion-safe:after:[animation-delay:260ms]";

/** The name of the video on stage, under "Vídeo 2 de 5" (or the mark of an extra). Give it the lesson as `key`. */
export function DayStageHead({ lesson, standing, className }: { lesson: LearningLessonProgress; standing: DayStanding; className?: string }) {
  return <header className={cn('motion-safe:animate-day-swap', className)}>
    <p className="m-0 mb-1 text-[0.8125rem] max-[641px]:mb-0.5 max-[641px]:text-[0.6875rem] font-extrabold tracking-[0.08em] text-signal uppercase">{lesson.isBonus ? extraLabel(lesson) : `Vídeo ${standing.numberOf(lesson)} de ${standing.counted.length}`}</p>
    <h2 className="m-0 text-[clamp(1.25rem,2vw,1.75rem)] leading-[1.2] font-extrabold tracking-[-0.015em] text-balance text-white wrap-anywhere max-[641px]:text-[1rem]" data-no-translate>{lesson.title}</h2>
  </header>;
}

/** Back to the video before and forward to what comes next, a video or a game, with a quiet word on the video on stage in between. */
export function DayControls({ lesson, canGoBack, canGoForward, closed = null, busy = false, onBack, onForward }: {
  lesson: LearningLessonProgress;
  canGoBack: boolean;
  canGoForward: boolean;
  /** The next day has not opened yet: when it does ("Dia 4 abre amanhã"), in the place of the way to it. */
  closed?: string | null;
  /** A video is being changed: both wait. */
  busy?: boolean;
  onBack: () => void;
  onForward: () => void;
}) {
  // finished now, in this visit: the yellow line of the brand draws itself under the word
  const live = useJustDone(lesson.id, lesson.isCompleted);
  return <div className="grid grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-3 max-[641px]:gap-2" data-day-controls>
    <button className={cn(control, backControl)} disabled={!canGoBack || busy} onClick={onBack} type="button">
      <ArrowLeft aria-hidden="true" className={cn(controlArrow, 'motion-safe:group-enabled/control:group-hover/control:[transform:translateX(-3px)]')} /> <span className="max-[641px]:absolute max-[641px]:size-[1px] max-[641px]:overflow-hidden max-[641px]:[clip-path:inset(50%)]">Vídeo anterior</span>
    </button>
    {lesson.isBonus
      ? <span className={status} data-day-status>{extraLabel(lesson)}</span>
      // a quiet line: done, or how much was watched; nothing before the video starts
      : <span className={cn(status, 'empty:invisible', lesson.isCompleted && completeStatus, live && liveStatus)} data-day-status>
        {lesson.isCompleted
          ? <><Check aria-hidden="true" className="size-4 flex-none" />Concluído</>
          : lesson.watchedPercentage > 0 ? `${lesson.watchedPercentage}% assistido` : null}
      </span>}
    {closed && !canGoForward
      ? <p className="m-0! inline-flex min-h-12 items-center gap-2 rounded-xl bg-white/10 px-4 text-[0.9375rem]! leading-tight! font-bold text-white! max-[640px]:min-h-10 max-[640px]:rounded-full max-[640px]:px-3.5">
        <Lock aria-hidden="true" className="size-4 shrink-0 text-signal" strokeWidth={2.5} />{closed}
      </p>
      : <button className={cn(control, nextControl)} disabled={!canGoForward || busy} onClick={onForward} type="button">
        <span>Próximo</span> <ArrowRight aria-hidden="true" className={cn(controlArrow, 'motion-safe:group-enabled/control:group-hover/control:[transform:translateX(4px)]')} />
      </button>}
  </div>;
}

/** What the video is about, under the stage. Give it the lesson as `key`. */
export function DayAbout({ description }: { description: string }) {
  return <section aria-label="Sobre o vídeo" className="border-0 border-t border-solid border-white/12 pt-1 motion-safe:animate-day-swap">
    <h3 className="m-0 mt-3 mb-[0.3rem] text-[0.8125rem] font-extrabold tracking-[0.08em] text-white/70 uppercase">Sobre o vídeo</h3>
    <p className="m-0 max-w-[70ch] text-[1rem] leading-[1.6] text-white/88" data-no-translate>{description}</p>
  </section>;
}
