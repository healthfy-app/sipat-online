import { ArrowLeft, CalendarDays, Lock } from 'lucide-react';
import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { cn } from '@/lib/utils';
import type { DayStanding } from './dayLessons';
import { dayRing, dayStage, dayTop } from './dayStyles';

/** The way back to the training; without an address (the preview) it is drawn but not followed. */
export function DayBack({ to }: { to?: string }) {
  const classes = cn('group/back inline-flex min-h-11 items-center gap-[0.4rem] rounded-full border border-solid border-edge bg-white py-0 pr-[0.9rem] pl-[0.7rem] text-[0.9375rem] font-bold text-forest no-underline transition-[border-color,transform] [transition-duration:160ms,200ms] [transition-timing-function:ease,var(--ease-out)] hover:border-forest max-[641px]:ml-[-0.625rem] max-[641px]:size-10 max-[641px]:min-h-10 max-[641px]:justify-center max-[641px]:border-transparent max-[641px]:bg-transparent max-[641px]:p-0', dayRing);
  const content = <><ArrowLeft aria-hidden="true" className="size-[1.1rem] transition-[transform] duration-200 ease-out motion-safe:group-hover/back:[transform:translateX(-3px)]" /> <span className="max-[641px]:sr-only">Seu treinamento</span></>;
  return to === undefined
    ? <span aria-hidden="true" className={cn(classes, 'pointer-events-none select-none')}>{content}</span>
    : <Link className={classes} to={to}>{content}</Link>;
}

/** The top of the day: the way back, which day it is, its name, and how far the participant got. */
export function DayTop({ back, word, position, date, title, subtitle, standing }: {
  back: ReactNode;
  /** "Dia" or "Módulo". */
  word: string;
  position: number | null;
  /** Already written out ("sexta-feira, 4 de dezembro"). */
  date: string | null;
  title: string;
  subtitle: string | null;
  standing: DayStanding;
}) {
  return <header className={dayTop}>
    {back}
    <DayHeading date={date} position={position} subtitle={subtitle} title={title} word={word} />
    <div className="grid gap-[0.4rem] max-[1101px]:col-span-full max-[641px]:grid-cols-[minmax(0,1fr)_auto] max-[641px]:items-center max-[641px]:gap-2.5 max-[641px]:[&>span]:order-1">
      <span className="text-right text-[0.875rem] font-bold text-ink-soft tabular-nums max-[1101px]:text-left max-[641px]:text-[0.75rem]">{standing.completed} de {standing.counted.length} vídeos · {standing.percentage}%</span>
      <div aria-label="Progresso do dia" aria-valuemax={100} aria-valuemin={0} aria-valuenow={standing.percentage} className="flex gap-[4px]" role="progressbar">
        {standing.counted.map(lesson => <span className={cn('relative h-[8px] max-[641px]:h-[4px] flex-1 overflow-hidden rounded-full transition-[background-color] duration-400 ease-[ease]', lesson.isCompleted ? 'bg-action' : 'bg-edge-mid')} key={lesson.id}>
          {!lesson.isCompleted && <i className="absolute inset-y-0 right-auto left-0 rounded-[inherit] bg-signal transition-[width] duration-600 ease-out" style={{ width: `${Math.min(100, Math.max(0, lesson.watchedPercentage))}%` }} />}
        </span>)}
      </div>
    </div>
  </header>;
}

function DayHeading({ word, position, date, title, subtitle }: { word: string; position: number | null; date: string | null; title: string; subtitle: string | null }) {
  return <div className="min-w-0">
    {(position !== null || date) && <p className="m-0 mb-[0.3rem] flex flex-wrap items-center gap-2 max-[641px]:mb-[0.15rem] max-[641px]:gap-1.5">
      {position !== null && <span className="rounded-full bg-signal px-[0.6rem] py-[0.15rem] text-[0.75rem] font-extrabold max-[641px]:px-2 max-[641px]:py-[0.1rem] max-[641px]:text-[0.6875rem] tracking-[0.04em] text-forest uppercase">{word} {position}</span>}
      {date && <span className="inline-flex items-center gap-[0.3rem] text-[0.875rem] font-semibold text-ink-soft first-letter:uppercase max-[641px]:text-[0.75rem]"><CalendarDays aria-hidden="true" className="size-[0.95rem]" />{date}</span>}
    </p>}
    <h1 className="m-0 text-[clamp(1.375rem,2.2vw,1.875rem)] leading-[1.15] font-extrabold tracking-[-0.02em] text-forest wrap-anywhere max-[641px]:text-[1rem]" data-no-translate="name">{title}</h1>
    {subtitle && <p className="m-0 mt-[0.2rem] text-[0.9375rem] font-semibold text-ink-soft" data-no-translate>{subtitle}</p>}
  </div>;
}

/** The page of a day that has not opened yet, for who came by its address: which day it is, when it opens, and the way back. */
export function DayClosed({ back, word, position, date, title, opens, action }: {
  back: ReactNode; word: string; position: number | null; date: string | null; title: string;
  /** When it opens, as it is said: "amanhã", "qui, 10/12". */
  opens: string;
  action: ReactNode;
}) {
  return <>
    <header className={dayTop}>
      {back}
      <DayHeading date={date} position={position} subtitle={null} title={title} word={word} />
    </header>
    <section className={cn(dayStage, 'justify-items-center gap-3! px-6! py-14! text-center max-[640px]:py-10!')} role="status">
      <span aria-hidden="true" className="grid size-16 place-items-center rounded-full bg-signal text-forest"><Lock className="size-7" strokeWidth={2.4} /></span>
      <h2 className="m-0! text-[clamp(1.375rem,2.4vw,1.875rem)]! leading-tight! font-extrabold! tracking-[-0.02em] text-balance text-white!">Este {word.toLocaleLowerCase('pt-BR')} abre {opens}</h2>
      <p className="m-0! max-w-[34rem] text-base! leading-normal! font-medium text-white/80!">Até lá, os dias que já abriram continuam disponíveis para você assistir.</p>
      <div className="mt-3">{action}</div>
    </section>
  </>;
}
