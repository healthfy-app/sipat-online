import { useDndContext, useDroppable } from '@dnd-kit/core';
import type { GameModule } from '@/api';
import { dropId } from './dropId';
import { maxGameRows, maxVideoRows, type CatalogVideo, type Subject } from '@/sipatBuilder/model';

/** The day as a place to drop on: whether the pointer is over it, what is being dragged and what dropping it would do. */
export function useDayDrop(dayIndex: number, { videoIds, games, usedIn }: { videoIds: string[]; games: { id: string }[]; usedIn?: Map<string, string> }) {
  const { setNodeRef, isOver } = useDroppable({ id: dropId(dayIndex) });
  const { active } = useDndContext();
  // while something is dragged every day shows it can take it; the one under the pointer says what the drop will do
  const dragged = active?.data.current as { video?: CatalogVideo; subject?: Subject; game?: GameModule } | undefined;
  const full = videoIds.length >= maxVideoRows;
  const preview = !isOver || !dragged ? ''
    : dragged.video
      ? videoIds.includes(dragged.video.id) ? 'Já está neste dia' : usedIn?.has(dragged.video.id) ? `Já está no ${usedIn.get(dragged.video.id)}` : full ? `Dia cheio (${maxVideoRows} vídeos)` : '+ 1 vídeo'
      : dragged.game
        ? games.some(game => game.id === dragged.game?.id) ? 'Já está neste dia' : games.length >= maxGameRows ? `Dia cheio (${maxGameRows} jogos)` : '+ 1 jogo'
        : dragged.subject ? dragged.subject.title : '';
  return { setNodeRef, isOver, dragged, preview };
}
