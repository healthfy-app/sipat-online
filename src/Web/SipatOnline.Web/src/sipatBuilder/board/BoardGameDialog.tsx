import type { GameModule } from '@/api';
import GameDialog from '@/sipatBuilder/tray/GameDialog';
import { replaceGame, type DaySlots } from '@/sipatBuilder/model';

/** A game opened from the board: from a day, or from the list of games (`dayIndex` null). */
export default function BoardGameDialog({ game, dayIndex, days, template, onPatchDay, onChanged, onClose }: {
  game: GameModule; dayIndex: number | null; days: DaySlots[]; template: boolean;
  onPatchDay: (index: number, patch: Partial<DaySlots>) => void;
  onChanged?: (message: string) => Promise<void> | void; onClose: () => void;
}) {
  return <GameDialog game={game} onClose={onClose} template={template}
    onDuplicated={async copy => {
      // the company's copy takes the game's place on the day it was opened from
      if (dayIndex !== null) onPatchDay(dayIndex, replaceGame(days[dayIndex], game.id, copy.id));
      await onChanged?.(`"${copy.title}" é um jogo da sua empresa agora: edite como quiser.`);
    }}
    onSaved={message => onChanged?.(message)} />;
}
