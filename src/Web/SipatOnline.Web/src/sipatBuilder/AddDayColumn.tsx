import { Plus } from 'lucide-react';
import { type PlanLock, whereItIs } from '@/plans/offers';
import { LockTag } from '@/plans/PlanPieces';

/** The last column, which adds a day. */
export default function AddDayColumn({ word, column, held, onAdd, onLocked }: {
  word: string; column: number; held: boolean; onAdd: () => void; onLocked?: (lock: PlanLock) => void;
}) {
  const lower = word.toLowerCase();
  return (
    <button aria-label="Adicionar dia" className="motion-safe:animate-builder-fade group flex flex-col items-center justify-center gap-2 border-l border-dashed border-border bg-muted/30 text-sm font-medium text-muted-foreground transition-colors hover:bg-accent hover:text-accent-foreground focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring max-[760px]:order-[99999] max-[760px]:mt-4 max-[760px]:min-h-14 max-[760px]:flex-row max-[760px]:gap-2.5 max-[760px]:rounded-2xl max-[760px]:border-[1.5px] max-[760px]:border-dashed max-[760px]:border-primary/55 max-[760px]:bg-transparent max-[760px]:font-bold max-[760px]:text-primary max-[760px]:transition-[background-color,color,transform] max-[760px]:duration-150 max-[760px]:ease-out max-[760px]:motion-safe:active:scale-[0.98]"
      onClick={held ? () => onLocked?.('grid') : onAdd} style={{ gridColumn: column, gridRow: '1 / span 3' }} title={held ? `Mais um dia (${whereItIs('grid')})` : undefined} type="button">
      <span aria-hidden="true" className="grid size-9 place-items-center rounded-full border-2 border-dashed border-current transition-transform group-hover:scale-110 max-[760px]:size-7 max-[760px]:border-solid"><Plus className="size-4" /></span>
      <span className="text-xs max-[760px]:text-base"><span className="max-[760px]:hidden">{word}</span><span className="hidden max-[760px]:inline">Adicionar {lower}</span></span>
      {held && <LockTag compact lock="grid" />}
    </button>
  );
}
