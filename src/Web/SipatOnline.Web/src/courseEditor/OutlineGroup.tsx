import { ChevronRight, CirclePlus, Gamepad2 } from 'lucide-react';
import { isExtra } from '@/api';
import { cn } from '@/lib/utils';
import { maxGameRows } from '@/sipatBuilder/model';
import { LockTag } from '@/plans/PlanPieces';
import { whereItIs } from '@/plans/offers';
import { formatDuration, pluralize } from './courseFormat';
import { gamesIn, type LessonGroup } from './courseTrack';
import InlineText from './InlineText';
import MiniButton from './MiniButton';
import type { EditorLocks, OutlineActions } from './outlineContract';
import OutlineItem from './OutlineItem';

/** What a título offers at its end: one more video, one more game. */
const addLink = 'm-0 inline-flex min-h-8 cursor-pointer items-center gap-1.5 border-0 bg-transparent p-0 text-sm text-primary hover:underline hover:underline-offset-4 disabled:cursor-default disabled:no-underline disabled:opacity-50';

/** A título of the list: its name and arrows, its videos and games, and what can be added at its end. */
export default function OutlineGroup({ group, groupIndex, groupCount, isCollapsed, onToggle, selectedKey, flatItems, flatVideoIds, busy, gridBusy, actBusy, locks, actions }: {
  group: LessonGroup; groupIndex: number; groupCount: number; isCollapsed: boolean; onToggle: () => void; selectedKey: string | null;
  /** Every item and every video of the training in order. */
  flatItems: LessonGroup['items']; flatVideoIds: string[];
  busy: boolean; gridBusy: boolean; actBusy: boolean; locks: EditorLocks; actions: OutlineActions;
}) {
  const groupVideos = group.items.flatMap((item) => (item.kind === 'video' && !isExtra(item.video) ? [item.video] : []));
  const groupMs = groupVideos.reduce((sum, video) => sum + video.durationMilliseconds, 0);
  const groupGames = gamesIn(group.items);
  // a game is placed by the videos that come before it: a new one goes after the last video of the título
  const lastVideo = [...group.items].reverse().find((item) => item.kind === 'video');
  const endSlot = lastVideo?.kind === 'video' ? lastVideo.videoIndex + 1 : null;
  // as on the board of days: a título takes so many games between its videos
  const full = group.items.filter((item) => item.kind === 'activity').length >= maxGameRows;
  // an arrow stops at the first place of the first título and at the last of the last one: a título with no videos is a place too
  const endsOf = (item: LessonGroup['items'][number]) => {
    const [index, last] = item.kind === 'video' ? [flatVideoIds.indexOf(item.video.id), flatVideoIds.length - 1] : [flatItems.indexOf(item), flatItems.length - 1];
    return { atStart: groupIndex === 0 && index === 0, atEnd: groupIndex === groupCount - 1 && index === last };
  };
  return (
    <section aria-label={group.title} className="grid gap-0.5" data-no-translate="hints">
      <div className="group/title flex items-center gap-1 rounded-md bg-accent py-1.5 pl-1 pr-2">
        <button
          aria-expanded={!isCollapsed}
          aria-label={isCollapsed ? `Mostrar vídeos de ${group.title}` : `Recolher vídeos de ${group.title}`}
          className="relative m-0 grid size-6 min-h-0 shrink-0 cursor-pointer place-items-center rounded-sm border-0 bg-transparent p-0 text-primary hover:bg-card"
          onClick={onToggle}
          title={isCollapsed ? 'Mostrar vídeos' : 'Recolher'}
          type="button"
        >
          <span
            aria-hidden="true"
            className={cn(
              'text-[0.6875rem] font-bold tabular-nums transition-opacity',
              'group-hover/title:opacity-0 group-focus-within/title:opacity-0 max-[860px]:opacity-0',
              isCollapsed && 'opacity-0',
            )}
          >
            {groupIndex + 1}
          </span>
          <ChevronRight
            aria-hidden="true"
            className={cn(
              'absolute inset-0 m-auto size-4 opacity-0 transition-[opacity,rotate] duration-150',
              'group-hover/title:opacity-100 group-focus-within/title:opacity-100 max-[860px]:opacity-100',
              isCollapsed ? 'opacity-100' : 'rotate-90',
            )}
          />
        </button>
        <div className="min-w-0 flex-1">
          <InlineText className="font-semibold" disabled={gridBusy || !group.id} label={`Nome do título ${groupIndex + 1}`}
            onCommit={(value) => actions.onRenameLesson(group.id, value)} value={group.title} />
          <span className="block px-1.5 text-xs tabular-nums text-muted-foreground">
            {pluralize(groupVideos.length, 'vídeo', 'vídeos')} · {formatDuration(groupMs)}{groupGames > 0 && ` · ${pluralize(groupGames, 'jogo', 'jogos')}`}
          </span>
        </div>
        {group.id && <span className="flex shrink-0 gap-0.5 opacity-0 transition-opacity group-hover/title:opacity-100 group-focus-within/title:opacity-100 max-[860px]:opacity-100">
          <MiniButton disabled={gridBusy || groupIndex === 0} label={`Mover ${group.title} para cima`} onClick={() => actions.onMoveLesson(group.id, -1)}>↑</MiniButton>
          <MiniButton disabled={gridBusy || groupIndex === groupCount - 1} label={`Mover ${group.title} para baixo`} onClick={() => actions.onMoveLesson(group.id, 1)}>↓</MiniButton>
          <MiniButton danger disabled={gridBusy || groupCount === 1} label={`Remover o título ${group.title}`} onClick={() => actions.onRemoveLesson(group.id)}>×</MiniButton>
        </span>}
      </div>
      {!isCollapsed && (
        <div className="ml-4 grid gap-0.5 border-l border-border pl-2">
          <ol aria-label={`Vídeos de ${group.title}`} className="m-0 mt-1 grid list-none gap-0.5 p-0">
            {group.items.map((item) => (
              <OutlineItem {...endsOf(item)} actBusy={actBusy} actions={actions} gridBusy={gridBusy} item={item} key={item.key} selected={item.key === selectedKey} />
            ))}
          </ol>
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
        </div>
      )}
    </section>
  );
}
