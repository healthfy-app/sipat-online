import { useState } from 'react';
import type { GameDifficulty, GameModule, LibraryGameMetric } from '@/api';
import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import type { DrillStep } from '@/drill/drillSteps';
import GameStage from '@/games/GameStage';
import LazyGamePlayer from '@/games/LazyGamePlayer';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';
import GameModuleRow from './GameModuleRow';

export default function GameModulesPanel({
  modules,
  subjectNames = new Map(),
  hasModules = false,
  onClearFilters = () => undefined,
  busy,
  onCreate,
  onEdit,
  onDelete,
  canChange = () => true,
  onDuplicate,
  onVersion,
  onRemake,
  onToggleRanking,
  onOpen,
  metrics,
  ownerLabel = () => null,
  showType = true,
}: {
  modules: GameModule[];
  /** The names of the assuntos each game is filed under, by game. */
  subjectNames?: Map<string, string[]>;
  hasModules?: boolean;
  onClearFilters?: () => void;
  busy: boolean;
  onCreate: () => void;
  onEdit: (module: GameModule) => void;
  onDelete: (module: GameModule) => void;
  /** Whether the game can be changed by who is looking: a company changes only its own. Absent: every game can. */
  canChange?: (module: GameModule) => boolean;
  /** Makes a copy of the game that is the company's own (offered on the games it cannot change). */
  onDuplicate?: (module: GameModule) => void;
  /** Makes the same game at another level, beside this one. */
  onVersion?: (module: GameModule, level: GameDifficulty) => void;
  /** Starts a new game of another kind with what this one has. */
  onRemake?: (start: GameModule) => void;
  /** How each game goes with the participants (who played, stars, likes), by game; absent, the rows do not say. */
  metrics?: ReadonlyMap<string, LibraryGameMetric>;
  /** Turns "Vale para o ranking" on or off for a game, from its row (offered on the games that can be changed). */
  onToggleRanking?: (module: GameModule) => void;
  /** Opens what is behind a number of a game (see gameSteps); absent, the numbers are only read. */
  onOpen?: (step: DrillStep) => void;
  /** Whose the game is, said on its row: a company's name in the operation's list, "Da operação" in a company's. */
  ownerLabel?: (module: GameModule) => string | null | undefined;
  /** Says the kind of each game on its row; off where the whole list is of one kind. */
  showType?: boolean;
}) {
  const [testing, setTesting] = useState<GameModule | null>(null);
  return (
    <section aria-label="Jogos cadastrados" className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-4">
      {modules.length === 0 ? (
        hasModules
          ? <EmptyState action={<Button onClick={onClearFilters} variant="outline">Limpar filtros</Button>} title="Nenhum jogo corresponde à busca." />
          : <EmptyState action={<Button onClick={onCreate}>Criar o primeiro jogo</Button>} title="Nenhum jogo ainda." />
      ) : (
        <ul className={cn('m-0 grid list-none overflow-hidden rounded-lg bg-card p-0 shadow-card', cascade)}>
          {modules.map((module) => <GameModuleRow busy={busy} canChange={canChange(module)} key={module.id} metric={metrics?.get(module.id)} module={module} onDelete={onDelete} onDuplicate={onDuplicate}
            onEdit={onEdit} onOpen={onOpen} onRemake={onRemake} onTest={setTesting} onToggleRanking={onToggleRanking} onVersion={onVersion} owner={ownerLabel(module)} showType={showType} subjects={(subjectNames.get(module.id) ?? []).join(', ')} />)}
        </ul>
      )}
      {testing && <GameStage label={testing.title} onClose={() => setTesting(null)}>
        <LazyGamePlayer module={testing} onClose={() => setTesting(null)} />
      </GameStage>}
    </section>
  );
}
