import type { LearningActivity } from '@/api';
import { Button } from '@/components/ui/button';
import type { GameOutcome, GameResult } from '@/games/gameKit';
import GameStage from '@/games/GameStage';
import GamePlayer from '@/games/LazyGamePlayer';
import { useLearnerDoor } from '../door/useLearnerDoor';

/** The game of the day, over the page; where its result could not be sent, it says so and lets the person out. */
export function ActivityGame({ trackId, activity, busy, saveError, onClose, onFinished, onLeaveUnsaved }: {
  trackId: string;
  activity: LearningActivity;
  busy: boolean;
  saveError: string;
  onClose: (outcome?: GameOutcome) => void;
  onFinished: (best: GameResult) => void;
  onLeaveUnsaved: () => void;
}) {
  const { games } = useLearnerDoor();
  return <GameStage busy={busy} label={activity.module.title} onClose={() => onClose('skipped')}>
    <GamePlayer key={activity.id} module={activity.module} onClose={outcome => onClose(outcome)}
      onFinished={onFinished}
      onReact={liked => void games.saveReaction(trackId, activity.id, liked, activity.module.id).catch(() => undefined)} />
    {saveError && <div className="mt-2 flex flex-wrap items-center justify-between gap-2 rounded-xl bg-destructive-soft px-4 py-3 font-sans text-sm text-destructive" role="alert">
      <p className="m-0">{saveError}</p>
      <Button onClick={onLeaveUnsaved} size="sm" variant="outline">Fechar sem registrar</Button>
    </div>}
  </GameStage>;
}
