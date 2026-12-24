import type { GameDifficulty, GamificationGameType } from '@/api';
import { difficulties, levelHint } from '@/games/difficulty';
import { cn } from '@/lib/utils';

export default function GameLevelField({ gameType, difficulty, onChange }: { gameType: GamificationGameType; difficulty: GameDifficulty; onChange: (level: GameDifficulty) => void }) {
  return (
    <fieldset className="m-0 grid gap-2 border-0 p-0">
      <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">Nível</legend>
      <div className="flex flex-wrap gap-2">
        {difficulties.map((item) => (
          <label
            className={cn(
              'flex min-h-9 cursor-pointer items-center rounded-full border px-4 text-sm font-medium transition-colors focus-within:ring-2 focus-within:ring-ring',
              difficulty === item.value ? 'border-primary bg-accent text-accent-foreground' : 'border-border text-muted-foreground hover:bg-muted/60',
            )}
            key={item.value}
          >
            <input checked={difficulty === item.value} className="sr-only" name="game-module-difficulty" onChange={() => onChange(item.value)} type="radio" value={item.value} />
            {item.label}
          </label>
        ))}
      </div>
      <p className="m-0 text-[0.8125rem] text-muted-foreground">{levelHint(gameType, difficulty)}</p>
    </fieldset>
  );
}
