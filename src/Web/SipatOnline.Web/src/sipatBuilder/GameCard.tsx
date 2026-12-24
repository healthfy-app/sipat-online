import { useDraggable } from '@dnd-kit/core';
import { Gamepad2 } from 'lucide-react';
import type { GameModule } from '@/api';
import { gameTypeLabel } from '@/courseEditor/courseTrack';
import { cn } from '@/lib/utils';

/** A game in the list: the whole card drags onto a day; its joystick opens the game. */
export default function GameCard({ game, place, onOpen }: { game: GameModule; place?: string; onOpen?: (game: GameModule) => void }) {
  const { attributes, listeners, setNodeRef, isDragging } = useDraggable({ id: `game:${game.id}`, data: { game } });
  return <div aria-label={`Arrastar o jogo ${game.title}`} className={cn('flex h-16 w-60 cursor-grab short:h-12 touch-none items-center gap-2.5 rounded-[0.875rem] border border-warning/40 bg-card py-2 pr-2.5 pl-3 transition-[border-color,box-shadow,transform] hover:-translate-y-0.5 hover:border-warning hover:shadow-card active:cursor-grabbing motion-reduce:hover:translate-y-0', isDragging && 'opacity-40')} ref={setNodeRef} {...attributes} {...listeners}>
    {onOpen
      ? <button aria-label={`Abrir o jogo ${game.title}`} className="m-0 grid size-8 min-h-0 shrink-0 cursor-pointer place-items-center rounded-full border border-warning/50 bg-warning-soft p-0 text-warning transition-colors hover:border-warning hover:bg-warning hover:text-white"
        onClick={() => onOpen(game)} onKeyDown={event => event.stopPropagation()} onPointerDown={event => event.stopPropagation()} title="Abrir o jogo" type="button">
        <Gamepad2 aria-hidden="true" className="size-4" />
      </button>
      : <span aria-hidden="true" className="grid size-8 shrink-0 place-items-center rounded-full border border-warning/50 bg-warning-soft text-warning"><Gamepad2 className="size-4" /></span>}
    <div className="grid min-w-0 flex-1 gap-0.5">
      <strong className="line-clamp-2 text-[0.8125rem] leading-tight" data-no-translate title={game.title}>{game.title}</strong>
      <span className="flex min-w-0 items-center gap-1.5 overflow-hidden text-xs whitespace-nowrap text-muted-foreground">
        <span className="truncate">{gameTypeLabel(game)}</span>
        {place && <span className="shrink-0 rounded-full bg-accent px-1.5 py-px text-[0.625rem] leading-tight font-bold text-primary" title={`Já está no ${place}`}>{place}</span>}
      </span>
    </div>
  </div>;
}
