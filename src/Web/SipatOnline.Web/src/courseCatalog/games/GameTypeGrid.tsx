import { CircleHelp, Layers, Lightbulb, ListOrdered, PackageOpen, Puzzle, Route, ScanSearch, Scissors, ShieldAlert, TextCursorInput, TextSearch, type LucideIcon } from 'lucide-react';
import { useMemo } from 'react';
import type { GameModule, GamificationGameType } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { gameTypeOptions } from '@/games/gamificationGames';
import { cn } from '@/lib/utils';
import { cascade, lift } from '@/ui/motion';

/** How each kind of game looks wherever it shows: its picture and its tone (green for knowing, amber for deciding). */
export const gameTypeLook: Record<GamificationGameType, { icon: LucideIcon; warm: boolean; short: string }> = {
  Quiz: { icon: CircleHelp, warm: false, short: 'Perguntas de múltipla escolha.' },
  SafeOrRisky: { icon: ShieldAlert, warm: true, short: 'Arrastar cada situação para seguro ou arriscado.' },
  RiskSpotting: { icon: ScanSearch, warm: true, short: 'Achar os perigos numa imagem.' },
  Puzzle: { icon: Puzzle, warm: false, short: 'Montar uma imagem peça por peça.' },
  Memory: { icon: Layers, warm: false, short: 'Achar os pares que combinam.' },
  Scenario: { icon: Route, warm: true, short: 'Escolher a melhor atitude numa situação.' },
  Ordering: { icon: ListOrdered, warm: false, short: 'Pôr os passos na ordem certa.' },
  RiskCut: { icon: Scissors, warm: true, short: 'Cortar os riscos e deixar passar o que é seguro.' },
  Sorting: { icon: PackageOpen, warm: false, short: 'Levar cada carta para a caixa certa.' },
  FillGap: { icon: TextCursorInput, warm: false, short: 'Pôr na frase a palavra que falta.' },
  WordSearch: { icon: TextSearch, warm: false, short: 'Achar palavras escondidas entre as letras.' },
  SecretWord: { icon: Lightbulb, warm: false, short: 'Descobrir a palavra letra por letra, pela dica.' },
};

/** The picture of a kind of game, in its tone. */
export function GameTypeIcon({ type, className }: { type: GamificationGameType; className?: string }) {
  const look = gameTypeLook[type] ?? gameTypeLook.Quiz;
  const Icon = look.icon;
  return (
    <span aria-hidden="true" className={cn('grid size-9 shrink-0 place-items-center rounded-md [&_svg]:size-4',
      look.warm ? 'bg-warning-soft text-warning' : 'bg-accent text-accent-foreground', className)}>
      <Icon />
    </span>
  );
}

/** How many games there are of each kind. */
function countByType(modules: GameModule[]): Map<GamificationGameType, number> {
  const counts = new Map<GamificationGameType, number>();
  for (const module of modules) counts.set(module.gameType, (counts.get(module.gameType) ?? 0) + 1);
  return counts;
}

/**
 * The kinds of game as squares to choose from: one opens the games of that kind. A retired kind shows only while
 * there are still games of it.
 */
export default function GameTypeGrid({ modules, onPick, compact = false, disabled = false, showCount = true }: {
  modules: GameModule[];
  onPick: (type: GamificationGameType) => void;
  /** Inside a dialog: smaller squares, two or three a row. */
  compact?: boolean;
  disabled?: boolean;
  /** Off where the squares choose a kind for a new game: how many exist does not matter there. */
  showCount?: boolean;
}) {
  const counts = useMemo(() => countByType(modules), [modules]);
  const types = gameTypeOptions.filter((option) => !option.retired || (counts.get(option.value) ?? 0) > 0);

  return (
    <ul aria-label="Tipos de jogo" className={cn('m-0 grid list-none p-0', cascade,
      compact ? 'grid-cols-3 gap-2.5 max-sm:grid-cols-2' : 'grid-cols-3 gap-4 max-[900px]:grid-cols-2 max-[520px]:grid-cols-1')}>
      {types.map((option) => {
        const count = counts.get(option.value) ?? 0;
        return (
          <li key={option.value}>
            <button
              aria-label={showCount ? `${option.label}: ${pluralize(count, 'jogo', 'jogos')}` : option.label}
              className={cn(
                'group m-0 grid h-full w-full cursor-pointer content-start justify-items-start gap-2.5 rounded-xl border border-border bg-card text-left shadow-card',
                'hover:border-primary focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring active:scale-[0.985] disabled:cursor-default disabled:opacity-50',
                lift, compact ? 'min-h-0 p-3.5' : 'min-h-40 p-5',
              )}
              disabled={disabled}
              onClick={() => onPick(option.value)}
              type="button"
            >
              <span className="flex w-full items-start justify-between gap-2">
                <GameTypeIcon className={cn('transition-transform duration-200 ease-out motion-safe:group-hover:scale-110', compact ? 'size-9' : 'size-12 rounded-lg [&_svg]:size-6')} type={option.value} />
                {showCount && <span className={cn('rounded-full bg-muted px-2 py-0.5 font-semibold tabular-nums text-muted-foreground', compact ? 'text-[0.6875rem]' : 'text-xs')}>{count}</span>}
              </span>
              <strong className={cn('font-semibold leading-snug', compact ? 'text-sm' : 'text-base')}>{option.label}</strong>
              {(!compact || !showCount) && <span className="text-[0.8125rem] leading-relaxed text-muted-foreground">{gameTypeLook[option.value].short}</span>}
            </button>
          </li>
        );
      })}
    </ul>
  );
}
