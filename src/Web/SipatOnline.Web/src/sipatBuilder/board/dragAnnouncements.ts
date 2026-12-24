import type { Announcements } from '@dnd-kit/core';
import { dropId } from './dropId';
import type { DaySlots } from '@/sipatBuilder/model';

/** What a screen reader hears while something is carried: the item and the day by their names, in Portuguese. */
export function dragAnnouncements(days: DaySlots[]) {
  const carriedName = (data: { video?: { title?: string }; subject?: { title?: string }; game?: { title?: string }; draw?: { name?: string | null } } | undefined) =>
    data?.draw?.name ?? data?.video?.title ?? data?.game?.title ?? data?.subject?.title ?? 'O item';
  const dayName = (id: unknown) => {
    const index = days.findIndex((_, position) => dropId(position) === id);
    return index < 0 ? null : `dia ${index + 1}`;
  };
  const announcements: Announcements = {
    onDragStart: ({ active }) => `${carriedName(active.data.current)}: item pego. Leve até um dia e solte.`,
    onDragOver: ({ active, over }) => {
      const day = dayName(over?.id);
      return day ? `${carriedName(active.data.current)} está sobre o ${day}.` : `${carriedName(active.data.current)} está fora dos dias.`;
    },
    onDragEnd: ({ active, over }) => {
      const day = dayName(over?.id);
      return day ? `${carriedName(active.data.current)} foi colocado no ${day}.` : `${carriedName(active.data.current)} foi solto fora dos dias. Nada mudou.`;
    },
    onDragCancel: ({ active }) => `${carriedName(active.data.current)} voltou para a lista. Nada mudou.`,
  };
  const screenReaderInstructions = {
    draggable: 'Para pegar o item, aperte Espaço ou Enter. Com ele pego, use as setas para levar até um dia e aperte Espaço ou Enter para soltar. Esc cancela.',
  };
  return { announcements, screenReaderInstructions };
}
