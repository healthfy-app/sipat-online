import UpNextCard from '../UpNextCard';
import type { DayPlaylistGame, DayStep } from './dayLessons';

/** The countdown over the finished video to what comes next, a video or a game. */
export function DayUpNext({ step, games, onCancel, onPlay }: {
  step: DayStep; games: DayPlaylistGame[]; onCancel: () => void; onPlay: () => void;
}) {
  return (
    <UpNextCard
      key={step.kind === 'video' ? step.lesson.id : step.id}
      kind={step.kind}
      onCancel={onCancel}
      onPlay={onPlay}
      title={step.kind === 'video' ? step.lesson.title : games.find(game => game.id === step.id)?.title ?? 'Jogo'}
    />
  );
}
