import { Fragment } from 'react';
import type { LearningLessonProgress } from '@/api';
import type { DayPlaylistGame, DayStanding } from './dayLessons';
import { DayGameRow } from './DayGameRow';
import { DayVideoRow } from './DayVideoRow';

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
    <DayGameRow busy={busy} current={game.id === currentGameId} game={game} key={`game-${game.id}`} onStart={onStartGame} place={from + gameIndex} />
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
          <DayVideoRow busy={busy} current={isCurrent} index={lessonIndex} lesson={lesson} number={standing.numberOf(lesson)} onSelect={onSelect} playing={playing}
            section={showSection ? lesson.sectionTitle : null} />
          {gameRows(lesson.id, lessonIndex + 1)}
          </Fragment>
        );
      })}
    </ol>
  </section>;
}
