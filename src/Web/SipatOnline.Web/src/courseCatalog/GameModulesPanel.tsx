import { useState } from 'react';
import { Building2, Copy, Ellipsis, Play, Star, ThumbsUp, Trash2, Trophy } from 'lucide-react';
import type { GameDifficulty, GameModule, LibraryGameMetric } from '@/api';
import { difficulties, levelLabel, levelOf } from '@/games/difficulty';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { EmptyState } from '@/components/ui/page';
import { pluralize } from '@/courseEditor/courseFormat';
import { gameTypeLabel } from '@/courseEditor/courseTrack';
import GameStage from '@/games/GameStage';
import LazyGamePlayer from '@/games/LazyGamePlayer';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';
import { GameTypeIcon } from './GameTypeGrid';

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
  onToggleRanking,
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
  /** How each game goes with the participants (who played, stars, likes), by game; absent, the rows do not say. */
  metrics?: ReadonlyMap<string, LibraryGameMetric>;
  /** Turns "Vale para o ranking" on or off for a game, from its row (offered on the games that can be changed). */
  onToggleRanking?: (module: GameModule) => void;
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
          {modules.map((module) => {
            const metric = metrics?.get(module.id);
            const voted = metric ? metric.likes + metric.dislikes : 0;
            const changeable = canChange(module);
            const owner = ownerLabel(module);
            const detail = [
              showType ? gameTypeLabel(module) : '',
              levelLabel(levelOf(module)),
              module.questions.length > 0 ? pluralize(module.questions.length, 'pergunta', 'perguntas') : '',
              module.usageCount === 0 ? 'não usado em treinamentos' : `usado ${module.usageCount}×`,
            ].filter(Boolean).join(' · ');
            const subjects = (subjectNames.get(module.id) ?? []).join(', ');
            return (
              <li
                // rows far from the screen are not laid out or painted until they come near
                className="grid grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-3.5 border-b border-border px-4 py-3 transition-colors [contain-intrinsic-size:auto_4rem] [content-visibility:auto] last:border-0 hover:bg-muted/60 max-sm:grid-cols-[auto_minmax(0,1fr)]"
                key={module.id}
              >
                <GameTypeIcon type={module.gameType} />
                <div className="grid min-w-0 gap-0.5">
                  <strong className="flex min-w-0 items-center gap-2 text-[0.9375rem] font-semibold">
                    <span className="truncate" data-no-translate>{module.title}</span>
                    {owner && <span className="inline-flex shrink-0 items-center gap-1 rounded-[0.3125rem] bg-accent px-1.5 text-[0.6875rem] font-bold text-primary"><Building2 aria-hidden="true" className="size-3" /><span data-no-translate>{owner}</span></span>}
                  </strong>
                  <span className="truncate text-[0.8125rem] text-muted-foreground" title={[detail, subjects].filter(Boolean).join(' · ')}>{detail}{subjects && <> · <span data-no-translate>{subjects}</span></>}</span>
                  {metric && metric.players > 0 && (
                    <span className="flex flex-wrap items-center gap-x-3 gap-y-0.5 text-[0.8125rem] text-muted-foreground">
                      <span className="tabular-nums">{pluralize(metric.players, 'pessoa jogou', 'pessoas jogaram')}</span>
                      <span className="inline-flex items-center gap-1 tabular-nums"><Star aria-hidden="true" className="size-3.5 text-gold-193" fill="currentColor" />{metric.averageStars.toLocaleString('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 })} de 3</span>
                      {voted > 0 && <span className="inline-flex items-center gap-1 tabular-nums"><ThumbsUp aria-hidden="true" className="size-3.5 text-success" />
                        {Math.round(metric.likes / voted * 100)}% gostaram ({pluralize(voted, 'opinião', 'opiniões')})</span>}
                    </span>
                  )}
                </div>
                <div className="flex items-center gap-1 max-sm:col-span-2 max-sm:justify-end">
                  {onToggleRanking && changeable ? (
                    <Button
                      aria-label={module.countsForRanking ? `Tirar o jogo ${module.title} do ranking` : `Fazer o jogo ${module.title} valer para o ranking`}
                      aria-pressed={!!module.countsForRanking} className="transition-transform active:scale-90" disabled={busy} onClick={() => onToggleRanking(module)} size="icon-sm"
                      title={module.countsForRanking ? 'Vale para o ranking. Clique para tirar.' : 'Fazer valer para o ranking'}
                      variant="ghost">
                      <Trophy className={cn('transition-colors', module.countsForRanking ? 'text-warning' : 'text-muted-foreground/50')} fill={module.countsForRanking ? 'currentColor' : 'none'} />
                    </Button>
                  ) : module.countsForRanking && <span className="grid size-8 place-items-center" title="Vale para o ranking"><Trophy aria-label="Vale para o ranking" className="size-4 text-warning" fill="currentColor" /></span>}
                  <Button aria-label={`Testar jogo ${module.title}`} disabled={busy} onClick={() => setTesting(module)} size="sm" variant="ghost">
                    <Play /> Testar
                  </Button>
                  {changeable && <Button aria-label={`Editar jogo ${module.title}`} disabled={busy} onClick={() => onEdit(module)} size="sm" variant="outline">
                    Editar
                  </Button>}
                  {!changeable && onDuplicate && <Button aria-label={`Duplicar jogo ${module.title}`} disabled={busy} onClick={() => onDuplicate(module)} size="sm" variant="outline">
                    <Copy /> Duplicar
                  </Button>}
                  {changeable && (
                    <DropdownMenu>
                      <DropdownMenuTrigger asChild>
                        <Button aria-label={`Mais ações do jogo ${module.title}`} disabled={busy} size="icon-sm" variant="ghost"><Ellipsis /></Button>
                      </DropdownMenuTrigger>
                      <DropdownMenuContent>
                        {onDuplicate && <DropdownMenuItem onSelect={() => onDuplicate(module)}><Copy /> Duplicar</DropdownMenuItem>}
                        {onVersion && !module.tenantId && difficulties.filter(item => item.value !== levelOf(module)).map(item => (
                          <DropdownMenuItem key={item.value} onSelect={() => onVersion(module, item.value)}><Copy /> Criar no nível {item.label.toLowerCase()}</DropdownMenuItem>
                        ))}
                        <DropdownMenuItem aria-label={`Remover jogo ${module.title}`} onSelect={() => onDelete(module)} variant="destructive"><Trash2 /> Remover</DropdownMenuItem>
                      </DropdownMenuContent>
                    </DropdownMenu>
                  )}
                </div>
              </li>
            );
          })}
        </ul>
      )}
      {testing && <GameStage label={testing.title} onClose={() => setTesting(null)}>
        <LazyGamePlayer module={testing} onClose={() => setTesting(null)} />
      </GameStage>}
    </section>
  );
}
