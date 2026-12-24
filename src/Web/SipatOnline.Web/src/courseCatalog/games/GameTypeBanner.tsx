import type { GamificationGameType } from '@/api';
import { Button } from '@/components/ui/button';
import { gameTypeOptions } from '@/games/gamificationGames';
import { GameTypeIcon, gameTypeLook } from './GameTypeGrid';

/** The kind of the game being made, with the way to change it. */
export default function GameTypeBanner({ gameType, onChange }: { gameType: GamificationGameType; onChange: () => void }) {
  const typeOption = gameTypeOptions.find((option) => option.value === gameType);
  return (
    <div className="flex items-center gap-3 rounded-lg bg-muted/60 px-3 py-2.5">
      <GameTypeIcon type={gameType} />
      <span className="grid min-w-0 flex-1">
        <strong className="text-sm font-semibold leading-snug">{typeOption?.label}</strong>
        <span className="truncate text-[0.8125rem] text-muted-foreground">{gameTypeLook[gameType].short}</span>
      </span>
      <Button onClick={onChange} size="sm" variant="ghost">Trocar tipo</Button>
    </div>
  );
}
