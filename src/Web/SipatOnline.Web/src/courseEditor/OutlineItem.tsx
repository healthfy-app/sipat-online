import { CornerDownRight, Gamepad2 } from 'lucide-react';
import { isExtra } from '@/api';
import { cn } from '@/lib/utils';
import { durationLabel } from './courseFormat';
import { gameTypeLabel, placementOf, type LessonGroup } from './courseTrack';
import ExtraBadge from './ExtraBadge';
import InlineText from './InlineText';
import MiniButton from './MiniButton';
import type { OutlineActions } from './outlineContract';

/**
 * The arrows and the cross of a row show on the row in hand (and always where there is no pointer), in the cell its
 * duration has: a click on a row never lands on a cross that came under the pointer, and the row keeps its height.
 */
const rowActions = 'relative z-[1] col-start-3 row-start-1 hidden gap-0.5 max-[860px]:flex';

const momentOf = (milliseconds: number) => {
  const total = Math.floor(milliseconds / 1000);
  return `${String(Math.floor(total / 60)).padStart(2, '0')}:${String(total % 60).padStart(2, '0')}`;
};

/** A video or a game in its place in the list, with the games that stop the video under it. */
export default function OutlineItem({ item, selected, flatIndex, lastIndex, lastVideoIndex, gridBusy, actBusy, actions }: {
  item: LessonGroup['items'][number]; selected: boolean;
  /** Its place among the videos (a video) or among every item (a game), and the last place of each. */
  flatIndex: number; lastIndex: number; lastVideoIndex: number;
  gridBusy: boolean; actBusy: boolean; actions: OutlineActions;
}) {
  return (
    <>
      {/* the whole row takes the item to the preview; its name, arrows and cross keep their own click */}
      <li
        className={cn(
          'group/item relative grid min-h-8 cursor-pointer grid-cols-[1.25rem_minmax(0,1fr)_auto] items-center gap-x-1 rounded-sm px-1 transition-colors',
          selected ? 'bg-accent' : 'hover:bg-background',
        )}
        onClick={() => actions.onSelect(item.key)}
      >
        <span aria-hidden="true" className={cn('grid place-items-center text-xs tabular-nums', item.kind === 'activity' ? 'text-[#b07d00]' : 'text-muted-foreground')}>
          {item.kind === 'video' ? item.videoIndex + 1 : <Gamepad2 className="size-3.5" />}
        </span>
        {item.kind === 'video' ? <>
          <div className={cn('min-w-0', isExtra(item.video) && 'flex items-center gap-1.5')} onFocus={() => actions.onSelect(item.key)} role="presentation">
            <InlineText
              className={selected ? 'font-medium' : undefined}
              disabled={gridBusy}
              label={`Título do vídeo ${item.videoIndex + 1}`}
              onCommit={(value) => actions.onRenameVideo(item.video.id, value)}
              value={item.title}
            />
            {isExtra(item.video) && <ExtraBadge />}
          </div>
          <span
            className={cn(
              'col-start-3 row-start-1 inline-flex items-center justify-self-end gap-1.5 whitespace-nowrap text-xs tabular-nums text-muted-foreground max-[860px]:hidden',
              selected && 'invisible',
            )}
          >
            {durationLabel(item.video)}
          </span>
          <span className={cn(rowActions, selected && 'flex')}>
            <MiniButton disabled={gridBusy || flatIndex === 0} label={`Mover ${item.title} para cima`} onClick={() => actions.onMoveVideo(item.video.id, -1)}>↑</MiniButton>
            <MiniButton disabled={gridBusy || flatIndex === lastVideoIndex} label={`Mover ${item.title} para baixo`} onClick={() => actions.onMoveVideo(item.video.id, 1)}>↓</MiniButton>
            <MiniButton danger disabled={gridBusy} label={`Remover ${item.title} do treinamento`} onClick={() => actions.onRemoveVideo(item.video.id)}>×</MiniButton>
          </span>
        </> : <>
          <button
            aria-pressed={selected}
            className={cn('m-0 min-h-0 cursor-pointer truncate border-0 bg-transparent px-1.5 py-1.5 text-left text-sm leading-snug text-foreground', selected && 'font-medium')}
            onClick={() => actions.onSelect(item.key)}
            title={`${gameTypeLabel(item.module)} · ${item.title}`}
            type="button"
          >
            {item.title}
          </button>
          {/* a game moves like a video: past a video it changes place, past another game it changes turn */}
          <span className={cn(rowActions, selected && 'flex')}>
            <MiniButton disabled={actBusy || flatIndex === 0} label={`Mover ${item.title} para cima`} onClick={() => actions.onMoveActivity(placementOf(item), -1)}>↑</MiniButton>
            <MiniButton disabled={actBusy || flatIndex === lastIndex} label={`Mover ${item.title} para baixo`} onClick={() => actions.onMoveActivity(placementOf(item), 1)}>↓</MiniButton>
            <MiniButton danger disabled={actBusy} label={`Tirar ${item.title} do treinamento`} onClick={() => actions.onRemoveActivity(placementOf(item))}>×</MiniButton>
          </span>
        </>}
      </li>
      {/* the games that stop this video, under it, each at its moment: taking the video to the preview is where they are changed */}
      {item.kind === 'video' && item.checkpoints.map((checkpoint) => (
        <li key={checkpoint.id}>
          <button
            aria-label={`Jogo no meio de ${item.title}, aos ${momentOf(checkpoint.timeMilliseconds)}: ${checkpoint.module.title}`}
            className="m-0 flex min-h-6 w-full cursor-pointer items-center gap-1.5 rounded-sm border-0 bg-transparent py-0.5 pl-6 pr-1 text-left text-xs text-muted-foreground transition-colors hover:text-foreground"
            onClick={() => actions.onSelect(item.key)}
            title={`No meio do vídeo, aos ${momentOf(checkpoint.timeMilliseconds)}: ${checkpoint.module.title}`}
            type="button"
          >
            <CornerDownRight aria-hidden="true" className="size-3.5 shrink-0 opacity-50" />
            <span className="shrink-0 rounded-full bg-warning-soft px-1.5 font-mono text-[0.6875rem] font-semibold tabular-nums text-warning">{momentOf(checkpoint.timeMilliseconds)}</span>
            <span className="min-w-0 truncate">{checkpoint.module.title}</span>
          </button>
        </li>
      ))}
    </>
  );
}
