import { KeyboardSensor, PointerSensor, useSensor, useSensors, type DragEndEvent, type DragStartEvent } from '@dnd-kit/core';
import { useState } from 'react';
import type { Draw, GameModule } from '@/api';
import { dropId } from './dropId';
import { addGame, type CatalogVideo, type DaySlots, type Subject } from '@/sipatBuilder/model';
import type { useGridDays } from '@/sipatBuilder/useGridDays';

type Carried = { video?: CatalogVideo; subject?: Subject; game?: GameModule; draw?: Draw };

/** Dragging onto the days: what rides under the pointer and what a drop on a day does with it. */
export function useBoardDrag({ days, canCustomizeGrid, gamesEditable, grid, dropDraw }: {
  days: DaySlots[]; canCustomizeGrid: boolean; gamesEditable: boolean;
  grid: Pick<ReturnType<typeof useGridDays>, 'applyTheme' | 'addVideo' | 'patchGames'>;
  dropDraw: (draw: Draw, day: number) => void;
}) {
  const { applyTheme, addVideo, patchGames } = grid;
  // what is being dragged rides under the pointer until it is dropped
  const [carried, setCarried] = useState<Carried | null>(null);
  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 6 } }), useSensor(KeyboardSensor));
  const onDragStart = ({ active }: DragStartEvent) => setCarried((active.data.current as typeof carried) ?? null);
  const onDragEnd = ({ active, over }: DragEndEvent) => {
    setCarried(null);
    const subject = active.data.current?.subject as { id: string } | undefined;
    const video = active.data.current?.video as { id: string } | undefined;
    const game = active.data.current?.game as { id: string } | undefined;
    const target = typeof over?.id === 'string' ? days.findIndex((_, index) => dropId(index) === over.id) : -1;
    if (target < 0) return;
    if (active.data.current?.draw) dropDraw(active.data.current.draw as Draw, target);
    else if (subject) applyTheme(target, subject.id);
    else if (video && canCustomizeGrid) addVideo(target, video.id);
    else if (game && gamesEditable) patchGames(target, addGame(days[target], game.id));
  };
  return { carried, sensors, onDragStart, onDragEnd, onDragCancel: () => setCarried(null) };
}
