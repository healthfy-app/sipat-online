import { ArrowLeft, ArrowRight, CalendarDays, Check, Gamepad2, Lock, Play, Trophy, X } from 'lucide-react';
import { Fragment, useState, type CSSProperties, type ReactNode } from 'react';
import type { LearningLessonProgress } from '@/api';
import { cn } from '@/lib/utils';
import { formatDuration } from '../learningHelpers';
import { extraLabel, type DayStanding } from './dayLessons';
import '../DayPage.css';
import { useJustDone } from './useJustDone';

/*
 * The pieces of the day the participant watches, as they look on the screen. They only show what they are given:
 * the participant's page feeds them from the server, and the training's preview from the board being built.
 */

/** The top of the day: the way back, which day it is, its name, and how far the participant got. */
export function DayTop({ back, word, position, date, title, subtitle, standing, currentId }: {
  back: ReactNode;
  /** "Dia" or "Módulo". */
  word: string;
  position: number | null;
  /** Already written out ("sexta-feira, 4 de dezembro"). */
  date: string | null;
  title: string;
  subtitle: string | null;
  standing: DayStanding;
  currentId: string | null;
}) {
  return <header className="day-top">
    {back}
    <DayHeading date={date} position={position} subtitle={subtitle} title={title} word={word} />
    <div className="day-progress">
      <span className="day-progress-text">{standing.completed} de {standing.counted.length} vídeos · {standing.percentage}%</span>
      <div aria-label="Progresso do dia" aria-valuemax={100} aria-valuemin={0} aria-valuenow={standing.percentage} className="day-progress-steps" role="progressbar">
        {standing.counted.map(lesson => <span className={lesson.isCompleted ? 'is-done' : lesson.id === currentId ? 'is-current' : ''} key={lesson.id}>
          {!lesson.isCompleted && <i style={{ width: `${Math.min(100, Math.max(0, lesson.watchedPercentage))}%` }} />}
        </span>)}
      </div>
    </div>
  </header>;
}

function DayHeading({ word, position, date, title, subtitle }: { word: string; position: number | null; date: string | null; title: string; subtitle: string | null }) {
  return <div className="day-heading">
    {(position !== null || date) && <p className="day-kicker">
      {position !== null && <span className="day-chip">{word} {position}</span>}
      {date && <span className="day-date"><CalendarDays aria-hidden="true" />{date}</span>}
    </p>}
    <h1>{title}</h1>
    {subtitle && <p className="day-subject">{subtitle}</p>}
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
    <header className="day-top">
      {back}
      <DayHeading date={date} position={position} subtitle={null} title={title} word={word} />
    </header>
    <section className="day-stage justify-items-center gap-3! px-6! py-14! text-center max-[640px]:py-10!" role="status">
      <span aria-hidden="true" className="grid size-16 place-items-center rounded-full bg-signal text-forest"><Lock className="size-7" strokeWidth={2.4} /></span>
      <h2 className="m-0! text-[clamp(1.375rem,2.4vw,1.875rem)]! leading-tight! font-extrabold! tracking-[-0.02em] text-balance text-white!">Este {word.toLocaleLowerCase('pt-BR')} abre {opens}</h2>
      <p className="m-0! max-w-[34rem] text-base! leading-normal! font-medium text-white/80!">Até lá, os dias que já abriram continuam disponíveis para você assistir.</p>
      <div className="mt-3">{action}</div>
    </section>
  </>;
}

/** Every video of the day watched: the trophy, and where to go next. */
export function DayDone({ word, position, action, closeKey, note, live }: {
  word: string; position: number | null; action: ReactNode;
  /** The day was finished now, in this visit: the card comes dark, with the mark of the brand (the gear and the line). */
  live?: boolean;
  /** What comes next when it cannot be gone to yet: "Dia 4 abre amanhã". */
  note?: string | null;
  /** When given, the card has an X, and once closed it stays closed for this key (the day) in this browser. */
  closeKey?: string;
}) {
  const stored = closeKey ? `sipat:day-done-closed:${closeKey}` : null;
  const [closed, setClosed] = useState(() => {
    if (!stored) return false;
    try { return localStorage.getItem(stored) === '1'; } catch { return false; }
  });
  if (closed) return null;
  return <section aria-label={position !== null ? `${word} concluído` : 'Tudo assistido'} className={cn('day-done relative', live && 'is-live', stored && 'pr-12!')} role="status">
    {stored && <button aria-label="Fechar o aviso" className="absolute top-2 right-2 grid size-9 cursor-pointer place-items-center rounded-full border-0 bg-transparent text-current opacity-70 transition hover:bg-black/5 hover:opacity-100 focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-signal"
      onClick={() => {
        setClosed(true);
        try { localStorage.setItem(stored, '1'); } catch { /* closed for now only */ }
      }} title="Fechar" type="button"><X aria-hidden="true" className="size-5" /></button>}
    <span aria-hidden="true" className="day-done-icon">{live ? <img alt="" src="/favicon.svg" /> : <Trophy />}</span>
    <div>
      <strong>{position !== null ? `${word} ${position} concluído!` : 'Tudo assistido!'}</strong>
      <p>Você assistiu a todos os vídeos. {note ? `O ${note}.` : 'Pode rever qualquer um quando quiser.'}</p>
    </div>
    {action}
  </section>;
}

/** The name of the video on stage, under "Vídeo 2 de 5" (or the mark of an extra). Give it the lesson as `key`. */
export function DayStageHead({ lesson, standing, className }: { lesson: LearningLessonProgress; standing: DayStanding; className?: string }) {
  return <header className={cn('day-stage-head', className)}>
    <p>{lesson.isBonus ? extraLabel(lesson) : `Vídeo ${standing.numberOf(lesson)} de ${standing.counted.length}`}</p>
    <h2>{lesson.title}</h2>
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
  return <div className="day-controls">
    <button className="day-control" disabled={!canGoBack || busy} onClick={onBack} type="button">
      <ArrowLeft aria-hidden="true" /> <span>Vídeo anterior</span>
    </button>
    {lesson.isBonus
      ? <span className="day-status">{extraLabel(lesson)}</span>
      // a quiet line: done, or how much was watched; nothing before the video starts
      : <span className={cn('day-status empty:invisible', lesson.isCompleted && 'is-complete', live && 'is-live')}>
        {lesson.isCompleted
          ? <><Check aria-hidden="true" />Concluído</>
          : lesson.watchedPercentage > 0 ? `${lesson.watchedPercentage}% assistido` : null}
      </span>}
    {closed && !canGoForward
      ? <p className="m-0! inline-flex min-h-12 items-center gap-2 rounded-xl bg-white/10 px-4 text-[0.9375rem]! leading-tight! font-bold text-white! max-[640px]:min-h-10 max-[640px]:rounded-full max-[640px]:px-3.5">
        <Lock aria-hidden="true" className="size-4 shrink-0 text-signal" strokeWidth={2.5} />{closed}
      </p>
      : <button className="day-control is-next" disabled={!canGoForward || busy} onClick={onForward} type="button">
        <span>Próximo</span> <ArrowRight aria-hidden="true" />
      </button>}
  </div>;
}

/** What the video is about, under the stage. Give it the lesson as `key`. */
export function DayAbout({ description }: { description: string }) {
  return <section aria-label="Sobre o vídeo" className="day-about">
    <h3>Sobre o vídeo</h3>
    <p>{description}</p>
  </section>;
}

/** The small bars of the video that is playing: the one thing that loops, still for who asked for less movement. */
function PlayingBars() {
  const bar = 'h-full flex-1 origin-bottom rounded-[2px] bg-current [transform:scaleY(.45)] motion-safe:animate-learning-bars';
  return <span className="inline-flex h-[0.9rem] w-[14px] flex-none items-end gap-[2px]">
    <i className={bar} /><i className={cn(bar, 'motion-safe:[animation-delay:150ms]')} /><i className={cn(bar, 'motion-safe:[animation-delay:300ms]')} />
  </span>;
}

/** What a row of the list is, before its small text: a play for a video, a gamepad for a game, whatever its state. */
const kindMark = 'size-3.5 shrink-0 self-center';

/** A game of the day in the list of videos: it sits after one video (or before the first, with no video named). */
export interface DayPlaylistGame { id: string; title: string; outcome: 'completed' | 'skipped' | null; afterLessonId: string | null }

/**
 * "Vídeos do dia": every video in order, each with its number (or check) and how much of it was watched. The games
 * that come between the videos and after them show in their place, and one tap plays them.
 */
export function DayPlaylist({ lessons, standing, currentId, currentGameId = null, playing, busy = false, onSelect, games = [], onStartGame }: {
  lessons: LearningLessonProgress[];
  standing: DayStanding;
  currentId: string | null;
  /** The game the person is at, after the video on stage: it is the one marked then. */
  currentGameId?: string | null;
  /** The video on stage is playing: its mark becomes moving bars. */
  playing: boolean;
  busy?: boolean;
  onSelect: (lesson: LearningLessonProgress) => void;
  /** The games between and after the videos, each after the video it follows. */
  games?: DayPlaylistGame[];
  onStartGame?: (gameId: string) => void;
}) {
  const gameRows = (afterLessonId: string | null, from: number) => games.filter(game => game.afterLessonId === afterLessonId).map((game, gameIndex) => (
    <li key={`game-${game.id}`} style={{ '--i': from + gameIndex } as CSSProperties}>
      <button
        aria-current={game.id === currentGameId ? 'step' : undefined}
        aria-label={`Jogo: ${game.title} · ${game.outcome === 'completed' ? 'Concluído' : game.outcome === 'skipped' ? 'Pulado' : 'Jogar'}`}
        className={`day-item is-game${game.id === currentGameId ? ' is-current' : ''}${game.outcome === 'completed' ? ' is-complete' : ''}`}
        disabled={busy || !onStartGame}
        onClick={() => onStartGame?.(game.id)}
        type="button"
      >
        <span aria-hidden="true" className={game.outcome === 'completed' ? 'day-item-mark' : 'day-item-mark bg-gold-40! text-gold-521!'}>
          {game.outcome === 'completed' ? <Check /> : <Gamepad2 className="stroke-[2.25]!" />}
        </span>
        <span className="day-item-copy">
          <span className="day-item-title">{game.title}</span>
          <span className="day-item-meta">
            <Gamepad2 aria-hidden="true" className={kindMark} />
            Jogo
            <span aria-hidden="true">·</span>
            {game.outcome === 'completed' ? 'Concluído' : game.outcome === 'skipped' ? 'Pulado, toque para jogar' : 'Toque para jogar'}
          </span>
        </span>
      </button>
    </li>
  ));
  const hasSections = new Set(lessons.map(lesson => lesson.sectionTitle).filter(Boolean)).size > 1;
  return <section aria-labelledby="learning-curriculum-title" className="day-playlist">
    <div className="day-playlist-head">
      <h2 id="learning-curriculum-title">Vídeos do dia</h2>
      <span>{standing.completed}/{standing.counted.length}</span>
    </div>
    <ol>
      {gameRows(null, 0)}
      {lessons.map((lesson, lessonIndex) => {
        const isCurrent = lesson.id === currentId && !currentGameId;
        const showSection = hasSections && lesson.sectionTitle && lesson.sectionTitle !== lessons[lessonIndex - 1]?.sectionTitle;
        return (
          <Fragment key={lesson.id}>
          <li style={{ '--i': lessonIndex } as CSSProperties}>
            {showSection && <p className="day-section">{lesson.sectionTitle}</p>}
            <button
              aria-current={isCurrent ? 'step' : undefined}
              className={`day-item${isCurrent ? ' is-current' : ''}${lesson.isCompleted ? ' is-complete' : ''}${lesson.isBonus ? ' is-extra' : ''}`}
              disabled={busy}
              onClick={() => onSelect(lesson)}
              type="button"
            >
              <span aria-hidden="true" className="day-item-mark">
                {lesson.isBonus ? <Play /> : lesson.isCompleted ? <Check /> : isCurrent && playing
                  ? <PlayingBars />
                  : standing.numberOf(lesson)}
              </span>
              <span className="day-item-copy">
                <span className="day-item-title">{lesson.title}</span>
                {lesson.isBonus
                  ? <span className="day-item-meta"><Play aria-hidden="true" className={cn(kindMark, 'fill-current')} />{extraLabel(lesson)}</span>
                  : <span className="day-item-meta">
                    <Play aria-hidden="true" className={cn(kindMark, 'fill-current')} />
                    {formatDuration(lesson.durationMilliseconds)}
                    <span aria-hidden="true">·</span>
                    {lesson.isCompleted ? 'Concluído' : lesson.watchedPercentage > 0 ? `${lesson.watchedPercentage}% assistido` : 'Não iniciado'}
                  </span>}
                {!lesson.isBonus && !lesson.isCompleted && lesson.watchedPercentage > 0 && <span aria-hidden="true" className="day-item-progress">
                  <span style={{ width: `${Math.min(100, Math.max(0, lesson.watchedPercentage))}%` }} />
                </span>}
              </span>
            </button>
          </li>
          {gameRows(lesson.id, lessonIndex + 1)}
          </Fragment>
        );
      })}
    </ol>
  </section>;
}
