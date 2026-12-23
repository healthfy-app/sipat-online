import { TooltipArrow } from '@radix-ui/react-tooltip';
import { ArrowRight, Check, ChevronDown, Heart, Lock, MessageCircle, Play } from 'lucide-react';
import { useEffect, useEffectEvent, useState, type ReactElement } from 'react';
import { Link } from 'react-router-dom';
import { getAssignedLearningTrack, listMyVideoReactions, type LearningLessonProgress, type LearningTrackCard, type MyVideoReaction } from '@/api';
import { commentTime } from '@/comments/commentText';
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip';
import { getCourseCover } from '@/courseCover';
import LessonPicture from './LessonPicture';
import { formatDuration, getTrackDisplayTitle, getTrackPath, isClosed, type DayGroup } from './learningHelpers';
import { opensWhen } from '@/trainings/dayOpening';
import { partWord } from '@/trainings/partWord';
import ProgressBar from './ProgressBar';
import './WeekVideos.css';

const weekday = new Intl.DateTimeFormat('pt-BR', { weekday: 'long', day: '2-digit', month: '2-digit', timeZone: 'UTC' });

/** "2026-11-09" -> "segunda-feira, 09/11". */
export function formatDayDate(date: string | null | undefined): string | null {
  if (!date || !/^\d{4}-\d{2}-\d{2}$/.test(date)) return null;
  const value = new Date(`${date}T00:00:00Z`);
  return Number.isNaN(value.getTime()) ? null : weekday.format(value);
}

type LessonsByTrack = Record<string, LearningLessonProgress[] | 'error'>;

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
  // the days that came with the home need no call of their own
  const hasHome = known !== undefined;
  const notCome = useEffectEvent((ids: string) => ids.split(',').filter(id => id && !known?.[id]));
    listMyVideoReactions().then(
      found => { if (current) setReactions(new Map(found.map(item => [item.lessonId, item]))); },
      () => undefined);
    return () => { current = false; };
  }, []);

  useEffect(() => {
    let current = true;
    for (const id of notCome(trackIds)) {
      getAssignedLearningTrack(id)
        .then(result => { if (current) setLessons(known => ({ ...known, [id]: result.lessons })); })
        .catch(() => { if (current) setLessons(known => ({ ...known, [id]: 'error' })); });
    }
    return () => { current = false; };
  }, [trackIds, hasHome]);

  return <TooltipProvider delayDuration={200}><section aria-labelledby="week-videos-title" className="week-videos">
    <div className="week-videos-heading">
      <h2 id="week-videos-title">Vídeos do treinamento</h2>
      <p>Vídeos e progresso organizados por dia.</p>
    </div>

    <div className="week-videos-days">
      {days.map((day, dayIndex) => {
        const total = day.tracks.reduce((sum, track) => sum + track.lessonCount, 0);
        const done = day.tracks.reduce((sum, track) => sum + track.completedLessonCount, 0);
        const date = formatDayDate(day.tracks[0]?.dayDate);
        const complete = total > 0 && done === total;
        const headingId = `week-day-${dayIndex}`;
        const bodyId = `week-day-body-${dayIndex}`;
        if (!reached.includes(day)) return <ClosedDay day={day} headingId={headingId} key={day.key} total={total} word={word} />;
        const open = (day.key === startsOpen) !== toggled.has(day.key);
        return <section aria-labelledby={headingId} className={`week-day${open ? '' : ' is-collapsed'}`} key={day.key}>
          <header className="week-day-header">
            <span aria-hidden="true" className={`week-day-number${complete ? ' is-done' : done > 0 ? ' is-progress' : ''}`}>
              {complete ? <Check /> : day.position ?? '•'}
            </span>
            <div className="week-day-heading">
              {/* the title as the company wrote it: the number is in the circle beside it */}
              <h3 id={headingId}>{day.title}</h3>
              <p>{date ? `${date} · ` : ''}{done === 0 ? `Ainda não começou · ${total} ${total === 1 ? 'vídeo' : 'vídeos'}` : `${done} de ${total} ${total === 1 ? 'vídeo assistido' : 'vídeos assistidos'}`}</p>
            </div>
            <div className="week-day-progress">
              <ProgressBar label={`Progresso de ${day.title}`} value={total === 0 ? 0 : Math.round((done / total) * 100)} />
            </div>
            {day.tracks[0] && <Link
              aria-label={`Ir para o ${day.position ? `${word} ${day.position}` : day.title}`}
              className="week-day-open"
              to={getTrackPath(day.tracks[0], allTracks)}
            >Abrir dia <ArrowRight aria-hidden="true" /></Link>}
            <button
              aria-controls={bodyId}
              aria-expanded={open}
              aria-label={`${open ? 'Recolher' : 'Abrir'} ${day.position ? `${word} ${day.position}` : day.title}`}
              className="week-day-toggle"
              onClick={() => toggle(day.key)}
              type="button"
            ><ChevronDown aria-hidden="true" /></button>
          </header>
          <div className="week-day-body" id={bodyId} inert={!open}>
          <div className="week-day-body-inner">

          {day.tracks.map(track => {
            const items = lessons[track.id];
            const path = getTrackPath(track, allTracks);
            const cover = track.coverUrl ?? getCourseCover(track.title);
            const subject = getTrackDisplayTitle(track.title);
            const nextId = Array.isArray(items) ? items.find(lesson => !lesson.isBonus && !lesson.isCompleted)?.id : undefined;
            return <div className="week-day-track" key={track.id}>
              {(day.tracks.length > 1 || subject !== day.title) && <p className="week-day-subject">{subject}</p>}
              {items === undefined && <p className="week-videos-note" role="status">Carregando os vídeos...</p>}
              {items === 'error' && <p className="week-videos-note">
                Não foi possível listar os vídeos. <Link to={path}>Abrir o dia</Link>
              </p>}
              {Array.isArray(items) && <ol className="week-video-grid">
                {items.map((lesson, index) => {
                  // an extra is an appendix: no progress, no number
                  const houseNumber = items.slice(0, index + 1).filter(item => !item.isBonus).length;
                  const state = lesson.isBonus ? 'todo' : lesson.isCompleted ? 'done' : lesson.watchedPercentage > 0 ? 'progress' : lesson.id === nextId ? 'next' : 'todo';
                  const reaction = reactions.get(lesson.id);
                  return <li key={lesson.id}>
                    <WithMyComment reaction={reaction}>
                    <Link className={`week-video relative is-${state}${lesson.isBonus ? ' is-extra' : ''}`} to={`${path}?video=${encodeURIComponent(lesson.id)}`}>
                      <span className="week-video-cover">
                        <LessonPicture cover={cover} lesson={lesson} />
                        {reaction && <ReactionMarks reaction={reaction} />}
                        <span aria-hidden="true" className="week-video-play">{lesson.isCompleted ? <Check /> : <Play />}</span>
                        {!lesson.isBonus && <span className="week-video-time">{formatDuration(lesson.durationMilliseconds)}</span>}
                        {state === 'progress' && <span aria-hidden="true" className="week-video-bar"><span style={{ width: `${lesson.watchedPercentage}%` }} /></span>}
                      </span>
                      <span className="week-video-body">
                        <span className="week-video-kicker">{lesson.isBonus ? 'Extra' : `Vídeo ${houseNumber}`}</span>
                        <strong>{lesson.title}</strong>
                        <span className="week-video-state">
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
  return <section aria-labelledby={headingId} className="grid grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-x-4 gap-y-2.5 rounded-[18px] border border-dashed border-[#c5d0cb] bg-white/55 p-5 motion-safe:animate-rise-in max-[640px]:grid-cols-[auto_minmax(0,1fr)] max-[640px]:p-4">
    <span aria-hidden="true" className="grid size-11 place-items-center rounded-full bg-[#dde5e1] text-[#3d514b]"><Lock className="size-[1.125rem]" strokeWidth={2.5} /></span>
    <div className="min-w-0">
      <h3 className="m-0! text-[1.1875rem]! leading-tight! font-extrabold! text-[#3d514b]! wrap-anywhere" id={headingId}>{day.title}</h3>
      <p className="m-0 mt-0.5 text-[0.875rem] leading-snug font-semibold text-[#3d514b]">{[day.position && `${word} ${day.position}`, `${total} ${total === 1 ? 'vídeo' : 'vídeos'}`].filter(Boolean).join(' · ')}</p>
    </div>
    <p className="m-0 w-fit rounded-full bg-[#e6ecea] px-4 py-2 text-[0.9375rem] leading-none font-bold whitespace-nowrap text-forest max-[640px]:col-start-2">Abre {opensWhen(opensOn)}</p>
  </section>;
}

/** The marks on the picture of a video: a heart when the person liked it, a balloon when the like has a feedback. */
function ReactionMarks({ reaction }: { reaction: MyVideoReaction }) {
  return <span aria-hidden="true" className="absolute top-2 left-2 flex gap-1.5">
    {reaction.liked && <span className="grid size-8 place-items-center rounded-full bg-white/95 shadow-[0_4px_12px_-4px_rgb(0_0_0/45%)] motion-safe:animate-rise-in">
      <Heart className="size-4" fill="#ff4d6d" stroke="#ff4d6d" strokeWidth={2.25} />
    </span>}
    {reaction.comment && <span className="grid size-8 place-items-center rounded-full bg-white/95 text-[#0f7a3d] shadow-[0_4px_12px_-4px_rgb(0_0_0/45%)] motion-safe:animate-rise-in motion-safe:[animation-delay:60ms]">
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
      className="w-max max-w-[min(20rem,calc(100vw-2rem))] rounded-2xl border-0 bg-[#0b241f] px-4 py-3 text-white shadow-[0_24px_48px_-16px_rgb(11_36_31/60%),inset_0_0_0_1px_rgb(255_255_255/8%)]"
      side="top"
      sideOffset={10}
    >
      <span className="mb-1.5 flex items-center gap-2 text-xs font-bold tracking-[0.06em] text-[#ffd166] uppercase">
        <MessageCircle aria-hidden="true" className="size-3.5" strokeWidth={2.5} />
        Seu feedback
        {reaction.commentedAt && <span className="font-semibold tracking-normal text-white/55 normal-case">· {commentTime(reaction.commentedAt)}</span>}
      </span>
      <span className="line-clamp-5 block text-[0.9375rem] leading-snug font-medium whitespace-pre-wrap text-white/92 wrap-anywhere">“{reaction.comment}”</span>
      <TooltipArrow className="fill-[#0b241f]" height={7} width={14} />
    </TooltipContent>
  </Tooltip>;
}
