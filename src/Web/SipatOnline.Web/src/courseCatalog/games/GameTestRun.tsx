import { ArrowLeft } from 'lucide-react';
import type { GameModule } from '@/api';
import { Button } from '@/components/ui/button';
import LazyGamePlayer from '@/games/LazyGamePlayer';

/** The game as the form has it now, to be played before saving. */
export default function GameTestRun({ game, onBack }: { game: GameModule; onBack: () => void }) {
  return (
    <div className="grid gap-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="m-0 text-sm text-muted-foreground">Teste com o que está no formulário agora. Nada é salvo.</p>
        <Button onClick={onBack} size="sm" variant="outline"><ArrowLeft /> Voltar à edição</Button>
      </div>
      <LazyGamePlayer
        module={game}
        onClose={onBack}
      />
    </div>
  );
}
