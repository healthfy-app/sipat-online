import { TooltipArrow } from '@radix-ui/react-tooltip';
import { ArrowRight, Check, ChevronDown, Heart, Lock, MessageCircle, Play } from 'lucide-react';
import { useEffect, useEffectEvent, useState, type ReactElement } from 'react';
import { Link } from 'react-router-dom';
import { getAssignedLearningTrack, listMyVideoReactions, type LearningLessonProgress, type LearningTrackCard, type MyVideoReaction } from '@/api';
import { commentTime } from '@/comments/commentText';
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip';
import { cn } from '@/lib/utils';
import { getCourseCover } from '@/courseCover';
import LessonPicture from './LessonPicture';
import { formatDayDate, formatDuration, getTrackDisplayTitle, getTrackPath, isClosed, type DayGroup } from './learningHelpers';
import { opensWhen } from '@/trainings/dayOpening';
import { partWord } from '@/trainings/partWord';
import ProgressBar from './ProgressBar';

type LessonsByTrack = Record<string, LearningLessonProgress[] | 'error'>;

const note = 'm-0 text-[0.9375rem] text-ink-soft';
// the "!" beats the participant's green ring on every link and button: on a day the ring is yellow
const ring = 'focus-visible:outline-3! focus-visible:outline-offset-2! focus-visible:outline-signal! focus-visible:outline-solid';
// a day never wraps: five videos to a row on a wide screen, a row that scrolls sideways on a narrow one
const videoRow = 'm-0 grid list-none grid-cols-5 gap-3.5 p-0 max-[1101px]:auto-cols-[minmax(13.5rem,40%)] max-[1101px]:grid-flow-col max-[1101px]:grid-cols-none max-[1101px]:overflow-x-auto max-[1101px]:overscroll-x-contain max-[1101px]:pb-2 max-[1101px]:[scroll-snap-type:x_proximity] max-[1101px]:[scrollbar-width:thin] max-[641px]:auto-cols-[minmax(14rem,78%)]';
const videoCard = 'group relative grid h-full grid-rows-[auto_1fr] overflow-hidden rounded-[14px] border border-solid bg-paper text-forest no-underline transition-[border-color,box-shadow,transform] [transition-duration:160ms,200ms,200ms] [transition-timing-function:ease,ease,var(--ease-out)] hover:border-forest motion-safe:hover:[transform:translateY(-2px)]';
const playMark = 'absolute top-1/2 left-1/2 grid size-12 place-items-center rounded-full [transform:translate(-50%,-50%)] transition-[transform,background-color] [transition-duration:200ms,160ms] [transition-timing-function:var(--ease-out),ease] motion-safe:group-hover:[transform:translate(-50%,-50%)_scale(1.08)]';

/** The videos of the SIPAT week, grouped by day. Each video opens the day at that video. */
export default function WeekVideos({ days, allTracks, known }: {
  days: DayGroup[]; allTracks: LearningTrackCard[];
  /** The videos of the days that already came with the home; a day missing here is asked for. */
  known?: Readonly<Record<string, LearningLessonProgress[]>>;
}) {
  const [asked, setLessons] = useState<LessonsByTrack>({});
  const lessons: LessonsByTrack = { ...asked, ...known };
  // the days start closed but one: the day to watch now (the first with a video left; the first day once all is watched).
  // The participant opens and closes any of them as they like; `toggled` keeps the days they changed.
  const [toggled, setToggled] = useState<ReadonlySet<string>>(new Set());
  const toggle = (key: string) => setToggled(known => { const next = new Set(known); if (!next.delete(key)) next.add(key); return next; });
  // (a day that has not opened yet is none of them: it has nothing to show)
  const reached = days.filter(day => !day.tracks.every(isClosed));
  const startsOpen = (reached.find(day => day.tracks.some(track => track.completedLessonCount < track.lessonCount)) ?? reached[0])?.key;
  const trackIds = reached.flatMap(day => day.tracks.map(track => track.id)).join(',');
  // "Dia" when the training has dates, "Módulo" when none of its parts has one
  const word = partWord(days.flatMap(day => day.tracks.map(track => track.dayDate)));
  // the videos the person liked: a heart on each, and the feedback of the like under the pointer
  const [reactions, setReactions] = useState<ReadonlyMap<string, MyVideoReaction>>(new Map());
  useEffect(() => {
    let current = true;
    listMyVideoReactions().then(
      found => { if (current) setReactions(new Map(found.map(item => [item.lessonId, item]))); },
      () => undefined);
    return () => { current = false; };
  }, []);

  // the days that came with the home need no call of their own
  const hasHome = known !== undefined;
  const notCome = useEffectEvent((ids: string) => ids.split(',').filter(id => id && !known?.[id]));
  useEffect(() => {
    let current = true;
    for (const id of notCome(trackIds)) {
      getAssignedLearningTrack(id)
        .then(result => { if (current) setLessons(known => ({ ...known, [id]: result.lessons })); })
        .catch(() => { if (current) setLessons(known => ({ ...known, [id]: 'error' })); });
    }
    return () => { current = false; };
  }, [trackIds, hasHome]);

  return <TooltipProvider delayDuration={200}><section aria-labelledby="week-videos-title" className="grid gap-5">
    <div className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-2">
      <h2 className="m-0 text-[1.5rem] font-extrabold tracking-[-0.02em] text-forest wrap-anywhere" id="week-videos-title">Vídeos do treinamento</h2>
      <p className={note}>Vídeos e progresso organizados por dia.</p>
    </div>

    <div className="grid gap-5">
      {days.map((day, dayIndex) => {
        const total = day.tracks.reduce((sum, track) => sum + track.lessonCount, 0);
        const done = day.tracks.reduce((sum, track) => sum + track.completedLessonCount, 0);
        const date = formatDayDate(day.tracks[0]?.dayDate);
        const complete = total > 0 && done === total;
        const headingId = `week-day-${dayIndex}`;
        const bodyId = `week-day-body-${dayIndex}`;
        if (!reached.includes(day)) return <ClosedDay day={day} headingId={headingId} key={day.key} total={total} word={word} />;
        const open = (day.key === startsOpen) !== toggled.has(day.key);
        const name = day.position ? `${word} ${day.position}` : day.title;
        return <section aria-labelledby={headingId} className="grid gap-4 rounded-[18px] border border-solid border-edge bg-white p-5 motion-safe:animate-week-day-rise max-[641px]:p-4" key={day.key}>
          <header className="grid grid-cols-[auto_minmax(0,1fr)_minmax(8rem,14rem)_auto_auto] items-center gap-x-4 gap-y-2 max-[641px]:grid-cols-[auto_minmax(0,1fr)_auto_auto]">
            <span aria-hidden="true" className={cn('grid size-11 place-items-center rounded-full text-[1.25rem] leading-none font-extrabold',
              complete ? 'bg-action text-white' : done > 0 ? 'bg-signal text-forest' : 'bg-forest text-white')}>
              {complete ? <Check className="size-5.5 stroke-3" /> : day.position ?? '•'}
            </span>
            <div className="min-w-0">
              {/* the title as the company wrote it: the number is in the circle beside it */}
              <h3 className="m-0 text-[1.1875rem] leading-[1.25] font-extrabold text-forest wrap-anywhere" data-no-translate="name" id={headingId}>{day.title}</h3>
              <p className="m-0 mt-[0.15rem] text-[0.875rem] font-semibold text-ink-soft first-letter:uppercase">{date ? `${date} · ` : ''}{done === 0 ? `Ainda não começou · ${total} ${total === 1 ? 'vídeo' : 'vídeos'}` : `${done} de ${total} ${total === 1 ? 'vídeo assistido' : 'vídeos assistidos'}`}</p>
            </div>
            <div className="max-[641px]:col-span-full max-[641px]:row-[2]">
              <ProgressBar barClassName="rounded-[inherit]" className="h-[8px] rounded-full bg-edge-mid" label={`Progresso de ${day.title}`} value={total === 0 ? 0 : Math.round((done / total) * 100)} />
            </div>
            {day.tracks[0] && <Link
              aria-label={`Ir para o ${name}`}
              className={cn('group/open inline-flex items-center gap-[0.4rem] rounded-full bg-forest px-[0.95rem] py-2 text-[0.875rem] font-bold whitespace-nowrap text-white no-underline hover:bg-action max-[641px]:gap-0 max-[641px]:p-[0.55rem] max-[641px]:text-[0px]', ring)}
              to={getTrackPath(day.tracks[0], allTracks)}
            >Abrir dia <ArrowRight aria-hidden="true" className="size-4 transition-[transform] duration-200 ease-[ease] group-hover/open:[transform:translateX(3px)] max-[641px]:size-[1.1rem]" /></Link>}
            <button
              aria-controls={bodyId}
              aria-expanded={open}
              aria-label={`${open ? 'Recolher' : 'Abrir'} ${name}`}
              className={cn('grid size-9 cursor-pointer place-items-center rounded-full border border-solid border-edge bg-white p-0 text-forest hover:border-forest', ring)}
              onClick={() => toggle(day.key)}
              type="button"
            ><ChevronDown aria-hidden="true" className={cn('size-5 motion-safe:transition-[transform] motion-safe:duration-260 motion-safe:ease-out', !open && '[transform:rotate(-90deg)]')} /></button>
          </header>
          <div className={cn('grid motion-safe:transition-[grid-template-rows,margin-top] motion-safe:duration-320 motion-safe:ease-out', open ? 'mt-[0.9rem] grid-rows-[1fr]' : 'mt-0 grid-rows-[0fr]')}
            id={bodyId} inert={!open}>
          <div className="grid min-h-0 gap-[0.6rem] overflow-hidden">

          {day.tracks.map(track => {
            const items = lessons[track.id];
            const path = getTrackPath(track, allTracks);
            const cover = track.coverUrl ?? getCourseCover(track.title);
            const subject = getTrackDisplayTitle(track.title);
            const nextId = Array.isArray(items) ? items.find(lesson => !lesson.isBonus && !lesson.isCompleted)?.id : undefined;
            return <div className="grid gap-[0.6rem]" key={track.id}>
              {(day.tracks.length > 1 || subject !== day.title) && <p className="m-0 text-[0.75rem] font-extrabold tracking-[0.08em] text-ink-soft uppercase" data-no-translate="name">{subject}</p>}
              {items === undefined && <p className={note} role="status">Carregando os vídeos...</p>}
              {items === 'error' && <p className={note}>
                Não foi possível listar os vídeos. <Link to={path}>Abrir o dia</Link>
              </p>}
              {Array.isArray(items) && <ol className={videoRow}>
                {items.map((lesson, index) => {
                  // an extra is an appendix: no progress, no number
                  const houseNumber = items.slice(0, index + 1).filter(item => !item.isBonus).length;
                  const state = lesson.isBonus ? 'todo' : lesson.isCompleted ? 'done' : lesson.watchedPercentage > 0 ? 'progress' : lesson.id === nextId ? 'next' : 'todo';
                  const reaction = reactions.get(lesson.id);
                  return <li className="max-[1101px]:snap-start" key={lesson.id}>
                    <WithMyComment reaction={reaction}>
                    <Link className={cn(videoCard, ring, state === 'next'
                      // the next video to watch: a firmer edge and a filled play, never an outline of another colour
                      ? 'border-forest shadow-[0_10px_24px_-16px_--alpha(var(--color-forest-deep)/55%)]'
                      : 'border-edge hover:shadow-[0_10px_24px_-14px_--alpha(var(--color-forest)/45%)]')} to={`${path}?video=${encodeURIComponent(lesson.id)}`}>
                      <span className="relative block aspect-video overflow-hidden bg-forest">
                        <LessonPicture className={cn('size-full object-cover', state === 'done' && '[filter:saturate(0.55)_brightness(0.8)]')} cover={cover} lesson={lesson} />
                        {reaction && <ReactionMarks reaction={reaction} />}
                        <span aria-hidden="true" className={cn(playMark, state === 'next' ? 'bg-forest text-white' : state === 'done' ? 'bg-action text-white' : 'bg-white/92 text-forest')}>
                          {lesson.isCompleted ? <Check className="size-5" /> : <Play className="size-5" />}
                        </span>
                        {!lesson.isBonus && <span className="absolute right-2 bottom-2 rounded-[6px] bg-black/68 px-[0.4rem] py-[0.1rem] text-[0.75rem] font-bold text-white tabular-nums">{formatDuration(lesson.durationMilliseconds)}</span>}
                        {state === 'progress' && <span aria-hidden="true" className="absolute right-0 bottom-0 left-0 h-[4px] bg-white/30"><span className="block h-full bg-signal" style={{ width: `${lesson.watchedPercentage}%` }} /></span>}
                      </span>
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
                })}
              </ol>}
            </div>;
          })}
          </div>
          </div>
        </section>;
      })}
    </div>
  </section></TooltipProvider>;
}

/** A day that has not opened yet: which one it is and when it opens. Nothing in it can be reached, so nothing in it is a link. */
function ClosedDay({ day, word, total, headingId }: { day: DayGroup; word: string; total: number; headingId: string }) {
  const opensOn = day.tracks.map(track => track.opensOn ?? '').sort()[0];
  return <section aria-labelledby={headingId} className="grid grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-x-4 gap-y-2.5 rounded-[18px] border border-dashed border-moss-152 bg-white/55 p-5 motion-safe:animate-rise-in max-[640px]:grid-cols-[auto_minmax(0,1fr)] max-[640px]:p-4">
    <span aria-hidden="true" className="grid size-11 place-items-center rounded-full bg-moss-85 text-ink-soft"><Lock className="size-[1.125rem]" strokeWidth={2.5} /></span>
    <div className="min-w-0">
      <h3 className="m-0! text-[1.1875rem]! leading-tight! font-extrabold! text-ink-soft! wrap-anywhere" data-no-translate="name" id={headingId}>{day.title}</h3>
      <p className="m-0 mt-0.5 text-[0.875rem] leading-snug font-semibold text-ink-soft">{[day.position && `${word} ${day.position}`, `${total} ${total === 1 ? 'vídeo' : 'vídeos'}`].filter(Boolean).join(' · ')}</p>
    </div>
    <p className="m-0 w-fit rounded-full bg-mist-62 px-4 py-2 text-[0.9375rem] leading-none font-bold whitespace-nowrap text-forest max-[640px]:col-start-2">Abre {opensWhen(opensOn)}</p>
  </section>;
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

/** What is said about the person's reaction, for who does not see the marks. */
function reactionLabel(reaction: MyVideoReaction | undefined): string {
  if (!reaction) return '';
  return [reaction.liked && 'Você curtiu', reaction.comment && 'Você deixou um feedback'].filter(Boolean).join(' · ');
}

/** Under the pointer (or the keyboard focus), the card shows the feedback of the person's like (never the comments under the video). */
function WithMyComment({ reaction, children }: { reaction: MyVideoReaction | undefined; children: ReactElement }) {
  if (!reaction?.comment) return children;
  return <Tooltip>
    <TooltipTrigger asChild>{children}</TooltipTrigger>
    <TooltipContent
      className="w-max max-w-[min(20rem,calc(100vw-2rem))] rounded-2xl border-0 bg-forest-deep px-4 py-3 text-white shadow-[0_24px_48px_-16px_--alpha(var(--color-forest-deep)/60%),inset_0_0_0_1px_rgb(255_255_255/8%)]"
      side="top"
      sideOffset={10}
    >
      <span className="mb-1.5 flex items-center gap-2 text-xs font-bold tracking-[0.06em] text-signal uppercase">
        <MessageCircle aria-hidden="true" className="size-3.5" strokeWidth={2.5} />
        Seu feedback
        {reaction.commentedAt && <span className="font-semibold tracking-normal text-white/55 normal-case">· {commentTime(reaction.commentedAt)}</span>}
      </span>
      <span className="line-clamp-5 block text-[0.9375rem] leading-snug font-medium whitespace-pre-wrap text-white/92 wrap-anywhere" data-no-translate>“{reaction.comment}”</span>
      <TooltipArrow className="fill-forest-deep" height={7} width={14} />
    </TooltipContent>
  </Tooltip>;
}
