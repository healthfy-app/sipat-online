import type { GamificationGameType } from '@/api';
import { Button } from '@/components/ui/button';
import { DialogActions } from '@/components/ui/dialog';
import GameTypeGrid from './GameTypeGrid';

/** The first step of a new game: its kind, chosen from the squares. */
export default function GameTypeChoice({ onPick, onCancel }: { onPick: (type: GamificationGameType) => void; onCancel: () => void }) {
  return (
    <div className="grid gap-4">
      <p className="m-0 text-sm text-muted-foreground">Que jogo você quer criar?</p>
      <GameTypeGrid compact modules={[]} onPick={onPick} showCount={false} />
      <DialogActions><Button onClick={onCancel} variant="outline">Cancelar</Button></DialogActions>
    </div>
  );
}
