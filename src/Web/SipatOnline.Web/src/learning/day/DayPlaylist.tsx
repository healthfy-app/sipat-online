import { Check, Gamepad2, Play } from 'lucide-react';
import { Fragment, type CSSProperties } from 'react';
import type { LearningLessonProgress } from '@/api';
import { cn } from '@/lib/utils';
import { formatDuration } from '../learningHelpers';
import { extraLabel, type DayStanding } from './dayLessons';
import { dayRing } from './dayStyles';

// the rows come one after the other: `--i` is the place of each
const row = 'motion-safe:animate-day-item motion-safe:[animation-delay:calc(200ms+var(--i,0)*45ms)]';
const item = cn('grid min-h-[3.75rem] w-full cursor-pointer grid-cols-[auto_minmax(0,1fr)] items-center gap-3 rounded-[14px] border border-solid px-3 py-[0.6rem] text-left text-forest transition-[background-color,border-color] duration-160 ease-[ease] disabled:cursor-progress', dayRing);
const currentItem = 'border-forest bg-paper';
const otherItem = 'border-transparent bg-transparent not-disabled:hover:bg-paper';
const mark = 'grid size-9 place-items-center rounded-full bg-edge-mid text-[0.9375rem] font-extrabold text-forest tabular-nums transition-[background-color,color] duration-250 ease-[ease]';
const doneMark = 'bg-action text-white';
const checked = 'motion-safe:animate-day-check';
const checkIcon = cn('size-[1.1rem] stroke-3', checked);
const copy = 'grid min-w-0 gap-[0.15rem]';
const itemTitle = 'text-[0.9375rem] leading-[1.3] font-bold wrap-anywhere';
const meta = 'flex flex-wrap gap-[0.35rem] text-[0.8125rem] font-semibold text-ink-soft tabular-nums';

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
    <li className={row} key={`game-${game.id}`} style={{ '--i': from + gameIndex } as CSSProperties}>
      <button
        aria-current={game.id === currentGameId ? 'step' : undefined}
        aria-label={`Jogo: ${game.title} · ${game.outcome === 'completed' ? 'Concluído' : game.outcome === 'skipped' ? 'Pulado' : 'Jogar'}`}
        className={cn(item, game.id === currentGameId ? currentItem : otherItem)}
        disabled={busy || !onStartGame}
        onClick={() => onStartGame?.(game.id)}
        type="button"
      >
        <span aria-hidden="true" className={cn(mark, game.outcome === 'completed' ? doneMark : 'bg-gold-40 text-gold-521')}>
          {game.outcome === 'completed' ? <Check className={checkIcon} /> : <Gamepad2 className="size-[1.1rem] stroke-[2.25]" />}
        </span>
        <span className={copy}>
          <span className={itemTitle}>{game.title}</span>
          <span className={meta}>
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
  return <section aria-labelledby="learning-curriculum-title" className="rounded-[20px] border border-solid border-edge bg-white p-4" data-day-playlist>
    <div className="mb-[0.6rem] flex items-baseline justify-between gap-3 px-1">
      <h2 className="m-0 text-[1.125rem] font-extrabold text-forest" id="learning-curriculum-title">Vídeos do dia</h2>
      <span className="text-[0.875rem] font-bold text-ink-soft tabular-nums" data-day-count>{standing.completed}/{standing.counted.length}</span>
    </div>
    <ol className="m-0 grid list-none gap-[0.35rem] p-0">
      {gameRows(null, 0)}
      {lessons.map((lesson, lessonIndex) => {
        const isCurrent = lesson.id === currentId && !currentGameId;
        const showSection = hasSections && lesson.sectionTitle && lesson.sectionTitle !== lessons[lessonIndex - 1]?.sectionTitle;
        return (
          <Fragment key={lesson.id}>
          <li className={row} style={{ '--i': lessonIndex } as CSSProperties}>
            {showSection && <p className="m-0 mx-1 mt-[0.6rem] mb-[0.3rem] text-[0.75rem] font-extrabold tracking-[0.08em] text-ink-soft uppercase">{lesson.sectionTitle}</p>}
            <button
              aria-current={isCurrent ? 'step' : undefined}
              className={cn(item, isCurrent ? currentItem : otherItem)}
              disabled={busy}
              onClick={() => onSelect(lesson)}
              type="button"
            >
              <span aria-hidden="true" className={cn(mark, isCurrent && 'bg-signal', lesson.isCompleted && doneMark)}>
                {lesson.isBonus ? <Play className={cn('size-[0.9rem] stroke-[2.5]', lesson.isCompleted && checked)} /> : lesson.isCompleted ? <Check className={checkIcon} /> : isCurrent && playing
                  ? <PlayingBars />
                  : standing.numberOf(lesson)}
              </span>
              <span className={copy}>
                <span className={itemTitle}>{lesson.title}</span>
                {lesson.isBonus
                  ? <span className={cn(meta, 'font-medium')}><Play aria-hidden="true" className={cn(kindMark, 'fill-current')} />{extraLabel(lesson)}</span>
                  : <span className={meta}>
                    <Play aria-hidden="true" className={cn(kindMark, 'fill-current')} />
                    {formatDuration(lesson.durationMilliseconds)}
                    <span aria-hidden="true">·</span>
                    {lesson.isCompleted ? 'Concluído' : lesson.watchedPercentage > 0 ? `${lesson.watchedPercentage}% assistido` : 'Não iniciado'}
                  </span>}
                {!lesson.isBonus && !lesson.isCompleted && lesson.watchedPercentage > 0 && <span aria-hidden="true" className="mt-[0.2rem] h-[4px] overflow-hidden rounded-full bg-edge-mid">
                  <span className="block h-full rounded-[inherit] bg-signal transition-[width] duration-600 ease-out-soft" style={{ width: `${Math.min(100, Math.max(0, lesson.watchedPercentage))}%` }} />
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
