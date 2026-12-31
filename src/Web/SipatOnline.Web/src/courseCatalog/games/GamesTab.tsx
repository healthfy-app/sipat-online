import { ArrowLeft, Trophy } from 'lucide-react';
import { lazy, Suspense } from 'react';
import type { GameDifficulty, GameModule, GamificationGameType, LibraryGameMetric } from '@/api';
import { Button } from '@/components/ui/button';
import { useDrill } from '@/drill/useDrill';
import type { gameTypeOptions } from '@/games/gamificationGames';
import GameModulesPanel from './GameModulesPanel';
import GameTypeGrid, { GameTypeIcon, gameTypeLook } from './GameTypeGrid';

const GamesDrill = lazy(() => import('./drill/GamesDrill'));

/** The games of the library: the kinds of game first, then the games of one kind (or of a search). */
export default function GamesTab({ showGameTypes, gameType, modules, typeModules, shownModules, subjectNames, metrics: gameMetrics, busy, onPickType, onBackToTypes, onClearFilters, onCreate, onDelete, onEdit, onMarkRanking, onRemake, onVersion }: {
  showGameTypes: boolean; gameType?: (typeof gameTypeOptions)[number];
  modules: GameModule[]; typeModules: GameModule[]; shownModules: GameModule[];
  subjectNames: Map<string, string[]>; metrics?: ReadonlyMap<string, LibraryGameMetric>; busy: boolean;
  onPickType: (type: GamificationGameType) => void; onBackToTypes: () => void; onClearFilters: () => void; onCreate: () => void;
  onDelete: (module: GameModule) => void; onEdit: (module: GameModule) => void;
  onMarkRanking: (games: GameModule[], counts: boolean) => void; onVersion: (module: GameModule, level: GameDifficulty) => void;
  onRemake: (start: GameModule) => void;
}) {
  const drill = useDrill();
  const rankedShown = shownModules.filter(module => module.countsForRanking).length;
  return (
    showGameTypes
      ? <GameTypeGrid modules={modules} onPick={onPickType} />
      : <div className="grid gap-3 motion-safe:animate-arrive" key={gameType?.value ?? 'search'}>
        <div className="flex flex-wrap items-center gap-x-3 gap-y-2">
          <Button onClick={onBackToTypes} size="sm" variant="ghost"><ArrowLeft /> Tipos de jogo</Button>
          {gameType && <span className="flex min-w-0 items-center gap-2.5">
            <GameTypeIcon type={gameType.value} />
            <span className="grid min-w-0">
              <strong className="text-[0.9375rem] font-semibold leading-snug">{gameType.label}</strong>
              <span className="text-[0.8125rem] text-muted-foreground">{gameTypeLook[gameType.value].short}</span>
            </span>
          </span>}
          {shownModules.length > 0 && <span className="ml-auto flex flex-wrap items-center gap-x-1.5 gap-y-1 text-[0.8125rem] text-muted-foreground max-sm:ml-0">
            <Trophy aria-hidden="true" className="size-4 shrink-0 text-warning" />
            <span><strong className="tabular-nums text-foreground">{rankedShown} de {shownModules.length}</strong> {rankedShown === 1 ? 'vale' : 'valem'} para o ranking</span>
            {rankedShown < shownModules.length && <Button disabled={busy} onClick={() => onMarkRanking(shownModules.filter(module => !module.countsForRanking), true)} size="sm" variant="ghost">
              Marcar os {shownModules.length - rankedShown} da lista
            </Button>}
            {rankedShown > 0 && <Button disabled={busy} onClick={() => onMarkRanking(shownModules.filter(module => module.countsForRanking), false)} size="sm" variant="ghost">
              Desmarcar os {rankedShown}
            </Button>}
          </span>}
        </div>
        <GameModulesPanel
          busy={busy}
          hasModules={typeModules.length > 0}
          metrics={gameMetrics}
          modules={shownModules}
          showType={!gameType}
          subjectNames={subjectNames}
          onClearFilters={onClearFilters}
          onCreate={onCreate}
          onDelete={onDelete}
          onEdit={onEdit}
          onRemake={onRemake}
          onToggleRanking={(module) => onMarkRanking([module], !module.countsForRanking)}
          onVersion={onVersion}
          onOpen={drill.open}
          ownerLabel={(module) => module.companyName}
        />
        {drill.steps.length > 0 && <Suspense fallback={null}><GamesDrill drill={drill} games={modules} /></Suspense>}
      </div>
  );
}
