import { Gamepad2, RotateCcw, Trophy, X } from 'lucide-react';
import { isExternal, isExtra } from '@/api';
import { Button } from '@/components/ui/button';
import { GameTypeIcon } from '@/courseCatalog/GameTypeGrid';
import { LockTag } from '@/plans/PlanPieces';
import { whereItIs } from '@/plans/offers';
import { pluralize } from './courseFormat';
import { noLocks, type EditorLocks } from './outlineContract';
import { gameTypeLabel, type TrackItem } from './courseTrack';

export interface ItemBarActions {
  /** Opens the choice of a game for the middle of a video, starting at the moment its preview is at. */
  onAddCheckpoint: (videoId: string) => void;
  /** Takes a game (by its turn in the video's own list) out of the middle of a video. */
  onRemoveCheckpoint: (videoId: string, index: number) => void;
  /** Gives the video back the title it has in the library. */
  onRestoreTitle: (videoId: string) => void;
}

const moment = (milliseconds: number) => {
  const total = Math.floor(milliseconds / 1000);
  return `${String(Math.floor(total / 60)).padStart(2, '0')}:${String(total % 60).padStart(2, '0')}`;
};

/**
 * What the item on the preview has that the list of the training does not say, in the bar over the preview. For a
 * video: the games that stop it, and the way to put one at the moment the preview is paused at. For a game: what it
 * is and where it comes. The list keeps the order, the names and what goes in and out.
 */
export default function CourseItemBar({ item, busy, actions, locks = noLocks }: {
  item: TrackItem | undefined;
  busy: boolean;
  actions: ItemBarActions;
  locks?: EditorLocks;
}) {
  if (!item) return null;

  if (item.kind === 'activity') {
    const details = [
      item.module.questions.length > 0 ? pluralize(item.module.questions.length, 'pergunta', 'perguntas') : '',
      item.opensLessonId ? `abre “${item.opensLessonTitle}”`
        : item.afterVideoCount === 0 ? 'antes do 1º vídeo' : `depois do ${item.afterVideoCount}º vídeo`,
    ].filter(Boolean).join(' · ');
    return (
      <p className="m-0 flex min-w-0 items-center gap-2 text-sm motion-safe:animate-arrive" key={item.key}>
        <GameTypeIcon className="size-7 [&_svg]:size-3.5" type={item.module.gameType} />
        <strong className="shrink-0 font-semibold">{gameTypeLabel(item.module)}</strong>
        <span className="truncate text-[0.8125rem] text-muted-foreground">{details}</span>
        {item.module.countsForRanking && (
          <span className="inline-flex shrink-0 items-center gap-1 text-[0.8125rem] font-medium text-warning max-sm:hidden">
            <Trophy aria-hidden="true" className="size-3.5" fill="currentColor" />Vale para o ranking
          </span>
        )}
      </p>
    );
  }

  const video = item.video;
  const restore = video.libraryTitle && video.libraryTitle !== item.title && (
    <Button aria-label="Restaurar título original" disabled={busy || locks.grid} onClick={() => actions.onRestoreTitle(video.id)} size="sm"
      title={`Voltar para “${video.libraryTitle}”, o título da biblioteca`} variant="ghost">
      <RotateCcw /> Título original
    </Button>
  );

  if (isExternal(video)) {
    return <>
      <p className="m-0 min-w-0 text-[0.8125rem] text-muted-foreground">
        {isExtra(video) ? 'Vídeo extra: sem duração, não conta no progresso nem no certificado.' : `Vídeo do ${video.provider}: conta no progresso e no certificado.`}
      </p>
      {restore}
    </>;
  }

  return <>
    <Button disabled={busy || (locks.activities && !locks.onLockedGames)} onClick={() => (locks.activities ? locks.onLockedGames?.() : actions.onAddCheckpoint(video.id))} size="sm" title={locks.activities ? `Disponível ${whereItIs('games')}` : 'O vídeo para no momento escolhido, a pessoa joga e o vídeo continua'} variant="outline">
      <Gamepad2 /> Jogo no meio do vídeo {locks.activities && locks.onLockedGames && <LockTag compact lock="games" />}
    </Button>
    {item.checkpoints.length === 0 ? (
      <span className="min-w-0 truncate text-[0.8125rem] text-muted-foreground max-[1180px]:hidden">Pause o vídeo no momento que quiser: o jogo entra ali.</span>
    ) : (
      <ul aria-label="Jogos no meio deste vídeo" className="m-0 flex min-w-0 list-none flex-wrap gap-1.5 p-0">
        {item.checkpoints.map((checkpoint) => (
          <li className="inline-flex min-w-0 items-center gap-1.5 rounded-full border border-border bg-card py-0.5 pl-1 pr-0.5 text-[0.8125rem] motion-safe:animate-arrive" key={checkpoint.id}>
            <span className="shrink-0 rounded-full bg-warning-soft px-1.5 py-px font-mono text-xs font-semibold tabular-nums text-warning">{moment(checkpoint.timeMilliseconds)}</span>
            <span className="max-w-44 truncate" data-no-translate title={checkpoint.module.title}>{checkpoint.module.title}</span>
            <button
              aria-label={`Tirar ${checkpoint.module.title} do vídeo`}
              className="m-0 grid size-6 min-h-0 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-muted-foreground transition-colors hover:bg-destructive-soft hover:text-destructive disabled:cursor-default disabled:opacity-40"
              disabled={busy || locks.activities}
              onClick={() => actions.onRemoveCheckpoint(video.id, checkpoint.index)}
              title="Tirar do vídeo"
              type="button"
            >
              <X className="size-3.5" />
            </button>
          </li>
        ))}
      </ul>
    )}
    {restore}
  </>;
}
