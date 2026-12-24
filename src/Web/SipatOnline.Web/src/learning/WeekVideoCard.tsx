import { Link } from 'react-router-dom';
import type { LearningLessonProgress, MyVideoReaction } from '@/api';
import { cn } from '@/lib/utils';
import { weekRing } from './weekStyles';
import { weekVideoState } from './weekVideoState';
import { WeekVideoPicture } from './WeekVideoPicture';
import { WithMyComment } from './WithMyComment';

const videoCard = 'group relative grid h-full grid-rows-[auto_1fr] overflow-hidden rounded-[14px] border border-solid bg-paper text-forest no-underline transition-[border-color,box-shadow,transform] [transition-duration:160ms,200ms,200ms] [transition-timing-function:ease,ease,var(--ease-out)] hover:border-forest motion-safe:hover:[transform:translateY(-2px)]';

/** A video in the row of its day: it opens the day at that video. */
export function WeekVideoCard({ lesson, houseNumber, nextId, reaction, cover, path }: {
  lesson: LearningLessonProgress;
  /** Its number among the videos of the day; the extras have none. */
  houseNumber: number;
  /** The video to watch next on this day. */
  nextId: string | undefined;
  reaction: MyVideoReaction | undefined;
  cover: string;
  /** The page of its day. */
  path: string;
}) {
  const state = weekVideoState(lesson, nextId);
  return <li className="max-[1101px]:snap-start">
    <WithMyComment reaction={reaction}>
    <Link className={cn(videoCard, weekRing, state === 'next'
      // the next video to watch: a firmer edge and a filled play, never an outline of another colour
      ? 'border-forest shadow-[0_10px_24px_-16px_--alpha(var(--color-forest-deep)/55%)]'
      : 'border-edge hover:shadow-[0_10px_24px_-14px_--alpha(var(--color-forest)/45%)]')} to={`${path}?video=${encodeURIComponent(lesson.id)}`}>
      <WeekVideoPicture cover={cover} lesson={lesson} reaction={reaction} state={state} />
      <span className="grid [align-content:start] gap-[0.2rem] px-3 pt-[0.65rem] pb-[0.8rem]">
        <span className="text-[0.75rem] font-bold tracking-[0.04em] text-ink-soft uppercase">{lesson.isBonus ? 'Extra' : `Vídeo ${houseNumber}`}</span>
        <strong className="text-[0.9375rem] leading-[1.3] font-bold wrap-anywhere" data-no-translate>{lesson.title}</strong>
        <span className={cn('mt-[0.15rem] text-[0.875rem]', state === 'done' ? 'font-semibold text-action-deep' : state === 'next' ? 'font-bold text-forest' : 'font-semibold text-ink-soft')}>
          {lesson.isBonus ? `Extra · ${lesson.provider ?? 'externo'}` : state === 'done' ? 'Assistido' : state === 'progress' ? `Continuar · ${Math.round(lesson.watchedPercentage)}%` : state === 'next' ? 'Próximo' : 'Para assistir'}
          {reaction && <span className="sr-only"> · {reactionLabel(reaction)}</span>}
        </span>
      </span>
    </Link>
    </WithMyComment>
  </li>;
}

/** What is said about the person's reaction, for who does not see the marks. */
function reactionLabel(reaction: MyVideoReaction | undefined): string {
  if (!reaction) return '';
  return [reaction.liked && 'Você curtiu', reaction.comment && 'Você deixou um feedback'].filter(Boolean).join(' · ');
}
