import { ChevronRight } from 'lucide-react';
import { isExtra } from '@/api';
import { cn } from '@/lib/utils';
import { formatDuration, pluralize } from './courseFormat';
import { gamesIn, type LessonGroup } from './courseTrack';
import InlineText from './InlineText';
import MiniButton from './MiniButton';
import type { OutlineActions } from './outlineContract';

/** The bar of a título: folding, its name, what it holds and the arrows that move or remove it. */
export default function OutlineGroupHeader({ group, groupIndex, groupCount, isCollapsed, onToggle, gridBusy, actions }: {
  group: LessonGroup; groupIndex: number; groupCount: number; isCollapsed: boolean; onToggle: () => void; gridBusy: boolean; actions: OutlineActions;
}) {
  const groupVideos = group.items.flatMap((item) => (item.kind === 'video' && !isExtra(item.video) ? [item.video] : []));
  const groupMs = groupVideos.reduce((sum, video) => sum + video.durationMilliseconds, 0);
  const groupGames = gamesIn(group.items);

  return (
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
  );
}
