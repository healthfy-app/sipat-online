import { ArrowDown, ArrowUp, Gamepad2, X } from 'lucide-react';
import { cn } from '@/lib/utils';

const rowButton = 'grid size-6 min-h-0 place-items-center rounded border-0 bg-transparent p-0 hover:bg-card disabled:opacity-30 max-[640px]:size-8';

/** A game of the day: it opens on a click; its arrows move it a step among the videos and games. No `title`: it was deleted. */
export default function DayGameRow({ dayIndex, gameId, title: called, first, last, editable, onOpenGame, onMoveGame, onRemoveGame }: {
  dayIndex: number; gameId: string; title: string | undefined; first: boolean; last: boolean; editable: boolean;
  onOpenGame?: (gameId: string) => void; onMoveGame?: (gameId: string, delta: -1 | 1) => void; onRemoveGame?: (gameId: string) => void;
}) {
  const title = called ?? 'Jogo removido';
  const name = <>
    <Gamepad2 aria-hidden="true" className="size-4 shrink-0" />
    <span className="min-w-0 flex-1 text-xs leading-snug font-semibold break-words short:line-clamp-2 short:text-[0.6875rem]" data-no-translate={called ? true : undefined}>{title}</span>
  </>;
  return <li className="group/game flex items-center gap-2 rounded-lg border border-warning/50 bg-warning-soft px-2 py-1.5 text-warning max-[760px]:px-2.5 max-[760px]:py-2">
    {onOpenGame
      ? <button aria-label={`Abrir o jogo ${title}`} className="m-0 flex min-h-0 min-w-0 flex-1 cursor-pointer items-center gap-2 border-0 bg-transparent p-0 text-left text-warning hover:underline hover:underline-offset-2" onClick={() => onOpenGame(gameId)} title="Abrir o jogo" type="button">{name}</button>
      : name}
    <span className={cn('shrink-0 rounded bg-warning/15 px-1.5 text-[0.625rem] font-bold tracking-wide uppercase short:@max-[12rem]:hidden', editable && 'group-hover/game:hidden group-focus-within/game:hidden max-[640px]:hidden')}>Jogo</span>
    {editable && <span className="hidden shrink-0 items-center text-warning group-hover/game:flex group-focus-within/game:flex max-[640px]:flex">
      <button aria-label={`Subir ${title}`} className={rowButton} disabled={first} onClick={() => onMoveGame?.(gameId, -1)} type="button"><ArrowUp className="size-3.5" /></button>
      <button aria-label={`Descer ${title}`} className={rowButton} disabled={last} onClick={() => onMoveGame?.(gameId, 1)} type="button"><ArrowDown className="size-3.5" /></button>
      <button aria-label={`Tirar ${title} do dia ${dayIndex + 1}`} className={cn(rowButton, 'hover:text-destructive')} onClick={() => onRemoveGame?.(gameId)} type="button"><X className="size-3.5" /></button>
    </span>}
  </li>;
}
