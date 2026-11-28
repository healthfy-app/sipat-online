import { useState } from 'react';
import { Building2, Copy, Play, Puzzle, Star, Tags, ThumbsUp, Trophy } from 'lucide-react';
import type { GameModule, LibraryGameMetric } from '@/api';
import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import { pluralize } from '@/courseEditor/courseFormat';
import { gameTypeLabel } from '@/courseEditor/courseTrack';
import GameStage from '@/games/GameStage';
import LazyGamePlayer from '@/games/LazyGamePlayer';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';

const warmTypes = new Set(['RiskSpotting', 'Scenario', 'SafeOrRisky']);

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
  onToggleRanking,
  metrics,
  ownerLabel = () => null,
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
  /** How each game goes with the participants (who played, stars, likes), by game; absent, the rows do not say. */
  metrics?: ReadonlyMap<string, LibraryGameMetric>;
  /** Turns "Vale para o ranking" on or off for a game, from its row (offered on the games that can be changed). */
  onToggleRanking?: (module: GameModule) => void;
  /** Whose the game is, said on its row: a company's name in the operation's list, "Da operação" in a company's. */
  ownerLabel?: (module: GameModule) => string | null | undefined;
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
          {modules.map((module) => (
            <li
              className="grid grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-3.5 border-b border-border px-4 py-3.5 transition-colors last:border-0 hover:bg-muted/60 max-sm:grid-cols-[auto_minmax(0,1fr)]"
              key={module.id}
            >
              <span
                aria-hidden="true"
                className={cn(
                  'grid size-9 place-items-center rounded-md',
                  warmTypes.has(module.gameType) ? 'bg-warning-soft text-warning' : 'bg-accent text-accent-foreground',
                )}
              >
                <Puzzle className="size-4" />
              </span>
              <div className="grid min-w-0 gap-0.5">
                <strong className="flex min-w-0 items-center gap-2 text-[0.9375rem] font-semibold">
                  <span className="truncate">{module.title}</span>
                  {ownerLabel(module) && <span className="inline-flex shrink-0 items-center gap-1 rounded-[0.3125rem] bg-accent px-1.5 text-[0.6875rem] font-bold text-primary"><Building2 aria-hidden="true" className="size-3" />{ownerLabel(module)}</span>}
                  {module.countsForRanking && <span className="inline-flex shrink-0 items-center gap-1 rounded-[0.3125rem] bg-warning-soft px-1.5 text-[0.6875rem] font-bold text-warning"><Trophy aria-hidden="true" className="size-3" />Vale para o ranking</span>}
                </strong>
                <span className="text-[0.8125rem] text-muted-foreground">
                  {gameTypeLabel(module)}
                  {module.questions.length > 0 && ` · ${pluralize(module.questions.length, 'pergunta', 'perguntas')}`}
                  {' · '}
                  {module.usageCount === 0 ? 'não usado em treinamentos' : `usado ${module.usageCount}×`}
                </span>
                {metrics?.get(module.id) && (() => {
                  const metric = metrics.get(module.id)!;
                  const voted = metric.likes + metric.dislikes;
                  return <span className="flex flex-wrap items-center gap-x-3 gap-y-0.5 text-[0.8125rem] text-muted-foreground">
                    <span className="tabular-nums">{pluralize(metric.players, 'pessoa jogou', 'pessoas jogaram')}</span>
                    <span className="inline-flex items-center gap-1 tabular-nums"><Star aria-hidden="true" className="size-3.5 text-[#f5b301]" fill="currentColor" />{metric.averageStars.toLocaleString('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 })} de 3</span>
                    <span className="inline-flex items-center gap-1 tabular-nums"><ThumbsUp aria-hidden="true" className="size-3.5 text-success" />
                      {voted ? `${Math.round(metric.likes / voted * 100)}% gostaram (${pluralize(voted, 'opinião', 'opiniões')})` : 'sem opiniões ainda'}</span>
                  </span>;
                })()}
                {(subjectNames.get(module.id)?.length ?? 0) > 0 && (
                  <span className="flex min-w-0 items-center gap-1.5 text-[0.8125rem] text-muted-foreground">
                    <Tags aria-hidden="true" className="size-3.5 shrink-0" />
                    <span className="truncate">{subjectNames.get(module.id)!.join(' · ')}</span>
                  </span>
                )}
              </div>
              <div className="flex gap-1.5 max-sm:col-span-2 max-sm:justify-end">
                <Button aria-label={`Testar jogo ${module.title}`} disabled={busy} onClick={() => setTesting(module)} size="sm" variant="ghost">
                  <Play /> Testar
                </Button>
                {onDuplicate && <Button aria-label={`Duplicar jogo ${module.title}`} disabled={busy} onClick={() => onDuplicate(module)} size="sm" variant="ghost">
                  <Copy /> Duplicar
                </Button>}
                {onToggleRanking && canChange(module) && <Button
                  aria-label={module.countsForRanking ? `Tirar o jogo ${module.title} do ranking` : `Fazer o jogo ${module.title} valer para o ranking`}
                  aria-pressed={!!module.countsForRanking} disabled={busy} onClick={() => onToggleRanking(module)} size="sm"
                  title={module.countsForRanking ? 'Vale para o ranking. Clique para tirar.' : 'Fazer valer para o ranking'}
                  variant={module.countsForRanking ? 'secondary' : 'ghost'}>
                  <Trophy className={module.countsForRanking ? 'text-warning' : undefined} /> Ranking
                </Button>}
                {canChange(module) && <>
                  <Button aria-label={`Editar jogo ${module.title}`} disabled={busy} onClick={() => onEdit(module)} size="sm" variant="outline">
                    Editar
                  </Button>
                  <Button aria-label={`Remover jogo ${module.title}`} disabled={busy} onClick={() => onDelete(module)} size="sm" variant="destructive">
                    Remover
                  </Button>
                </>}
              </div>
            </li>
          ))}
        </ul>
      )}
      {testing && <GameStage label={testing.title} onClose={() => setTesting(null)}>
        <LazyGamePlayer module={testing} onClose={() => setTesting(null)} />
      </GameStage>}
    </section>
  );
}
