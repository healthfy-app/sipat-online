import { CirclePlus, Gamepad2 } from 'lucide-react';
import { maxGameRows } from '@/sipatBuilder/model';
import { LockTag } from '@/plans/PlanPieces';
import { whereItIs } from '@/plans/offers';
import type { LessonGroup } from './courseTrack';
import type { EditorLocks, OutlineActions } from './outlineContract';

/** What a título offers at its end: one more video, one more game. */
const addLink = 'm-0 inline-flex min-h-8 cursor-pointer items-center gap-1.5 border-0 bg-transparent p-0 text-sm text-primary hover:underline hover:underline-offset-4 disabled:cursor-default disabled:no-underline disabled:opacity-50';

export default function OutlineGroupAdd({ group, busy, gridBusy, actBusy, locks, actions }: {
  group: LessonGroup; busy: boolean; gridBusy: boolean; actBusy: boolean; locks: EditorLocks; actions: OutlineActions;
}) {
  // a game is placed by the videos that come before it: a new one goes after the last video of the título
  const lastVideo = [...group.items].reverse().find((item) => item.kind === 'video');
  const endSlot = lastVideo?.kind === 'video' ? lastVideo.videoIndex + 1 : null;
  // as on the board of days: a título takes so many games between its videos
  const full = group.items.filter((item) => item.kind === 'activity').length >= maxGameRows;

  return (
    <div className="flex flex-wrap items-center gap-x-4 pl-1">
      <button className={addLink} disabled={gridBusy} onClick={() => actions.onAddVideo(group.id)} type="button">
        <CirclePlus aria-hidden="true" className="size-4" /> Novo vídeo
      </button>
      {endSlot !== null && (
        <button className={addLink} disabled={locks.activities && locks.onLockedGames ? busy : actBusy || full} onClick={() => (locks.activities && locks.onLockedGames ? locks.onLockedGames() : actions.onAddActivity(endSlot))}
          title={locks.activities ? `Disponível ${whereItIs('games')}` : full ? `Já são ${maxGameRows} jogos aqui, o máximo` : 'O jogo entra no fim; as setas levam para onde você quiser'} type="button">
          <Gamepad2 aria-hidden="true" className="size-4" /> Novo jogo {locks.activities && locks.onLockedGames && <LockTag compact lock="games" />}
        </button>
      )}
    </div>
  );
}
