import { Copy, Ellipsis, Play, Trash2, Trophy } from 'lucide-react';
import type { GameDifficulty, GameModule } from '@/api';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { difficulties, levelOf } from '@/games/difficulty';
import { gameLooks } from '@/games/gameTypes';
import { cn } from '@/lib/utils';
import { remakesOf } from './remakes';

export interface GameRowHandlers {
  onEdit: (module: GameModule) => void;
  onTest: (module: GameModule) => void;
  onDelete: (module: GameModule) => void;
  onDuplicate?: (module: GameModule) => void;
  onVersion?: (module: GameModule, level: GameDifficulty) => void;
  onRemake?: (start: GameModule) => void;
  onToggleRanking?: (module: GameModule) => void;
}

/** The buttons of a game's row: the ranking, trying it, changing it, copying and removing it. */
export default function GameRowActions({ module, changeable, busy, onEdit, onTest, onDelete, onDuplicate, onVersion, onRemake, onToggleRanking }: GameRowHandlers & { module: GameModule; changeable: boolean; busy: boolean }) {
  return (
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
      <Button aria-label={`Testar jogo ${module.title}`} disabled={busy} onClick={() => onTest(module)} size="sm" variant="ghost">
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
            {onRemake && <RemakeItems module={module} onRemake={onRemake} />}
            <DropdownMenuItem aria-label={`Remover jogo ${module.title}`} onSelect={() => onDelete(module)} variant="destructive"><Trash2 /> Remover</DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      )}
    </div>
  );
}

/** The other games this one can become: worked out only when the menu opens. */
function RemakeItems({ module, onRemake }: { module: GameModule; onRemake: (start: GameModule) => void }) {
  const remakes = remakesOf(module);
  if (remakes.length === 0) return null;
  return <>
    <DropdownMenuSeparator />
    <DropdownMenuLabel>Outro jogo com este conteúdo</DropdownMenuLabel>
    {remakes.map(remake => {
      const { icon: Icon, label } = gameLooks[remake.gameType];
      return <DropdownMenuItem key={remake.gameType} onSelect={() => onRemake({ ...module, ...remake })}><Icon /> {label}</DropdownMenuItem>;
    })}
    <DropdownMenuSeparator />
  </>;
}
