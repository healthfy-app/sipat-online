import { Check, Heart, MessageCircle, Play } from 'lucide-react';
import type { LearningLessonProgress, MyVideoReaction } from '@/api';
import { cn } from '@/lib/utils';
import LessonPicture from '@/learning/LessonPicture';
import { formatDuration } from '@/learning/learningHelpers';
import type { WeekVideoState } from './weekVideoState';

const playMark = 'absolute top-1/2 left-1/2 grid size-12 place-items-center rounded-full [transform:translate(-50%,-50%)] transition-[transform,background-color] [transition-duration:200ms,160ms] [transition-timing-function:var(--ease-out),ease] motion-safe:group-hover:[transform:translate(-50%,-50%)_scale(1.08)]';

/** The picture of a video of the week, with what the person did with it drawn over it. */
export function WeekVideoPicture({ lesson, state, cover, reaction }: {
  lesson: LearningLessonProgress; state: WeekVideoState; cover: string; reaction: MyVideoReaction | undefined;
}) {
  return <span className="relative block aspect-video overflow-hidden bg-forest">
    <LessonPicture className={cn('size-full object-cover', state === 'done' && '[filter:saturate(0.55)_brightness(0.8)]')} cover={cover} lesson={lesson} />
    {reaction && <ReactionMarks reaction={reaction} />}
    <span aria-hidden="true" className={cn(playMark, state === 'next' ? 'bg-forest text-white' : state === 'done' ? 'bg-action text-white' : 'bg-white/92 text-forest')}>
      {lesson.isCompleted ? <Check className="size-5" /> : <Play className="size-5" />}
    </span>
    {!lesson.isBonus && <span className="absolute right-2 bottom-2 rounded-[6px] bg-black/68 px-[0.4rem] py-[0.1rem] text-[0.75rem] font-bold text-white tabular-nums">{formatDuration(lesson.durationMilliseconds)}</span>}
    {state === 'progress' && <span aria-hidden="true" className="absolute right-0 bottom-0 left-0 h-[4px] bg-white/30"><span className="block h-full bg-signal" style={{ width: `${lesson.watchedPercentage}%` }} /></span>}
  </span>;
}

/** The marks on the picture of a video: a heart when the person liked it, a balloon when the like has a feedback. */
function ReactionMarks({ reaction }: { reaction: MyVideoReaction }) {
  return <span aria-hidden="true" className="absolute top-2 left-2 flex gap-1.5">
    {reaction.liked && <span className="grid size-8 place-items-center rounded-full bg-white/95 shadow-[0_4px_12px_-4px_rgb(0_0_0/45%)] motion-safe:animate-rise-in">
      <Heart className="size-4" fill="var(--color-heart)" stroke="var(--color-heart)" strokeWidth={2.25} />
    </span>}
    {reaction.comment && <span className="grid size-8 place-items-center rounded-full bg-white/95 text-action shadow-[0_4px_12px_-4px_rgb(0_0_0/45%)] motion-safe:animate-rise-in motion-safe:[animation-delay:60ms]">
      <MessageCircle className="size-4" fill="currentColor" fillOpacity={0.15} strokeWidth={2.25} />
    </span>}
  </span>;
}
