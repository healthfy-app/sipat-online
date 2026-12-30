import { useDroppable } from '@dnd-kit/core';
import { cn } from '@/lib/utils';

/** Where the edges of the cards inside a box show over it, up to four of them. */
const edges = ['left-[8%] -rotate-6', 'left-[42%] rotate-5', 'left-[24%] rotate-1', 'left-[54%] -rotate-3'];

/** A box of the game: it fills up with the cards that belong in it, opens under the one being carried, and takes a tap too. */
export function SortingBox({ place, label, look, kept, closed, answered, isRight, onChoose }: {
  place: number; label: string;
  /** Its colours. */
  look: string;
  /** How many cards are in. */
  kept: number;
  /** The easy level leaves this one out of the choice. */
  closed: boolean;
  answered: boolean;
  /** The card of the turn belongs here, and it was already answered. */
  isRight: boolean;
  onChoose: () => void;
}) {
  const { setNodeRef, isOver } = useDroppable({ id: `box-${place}`, disabled: answered || closed });
  return <button className={cn('group relative m-0 grid min-w-0 cursor-pointer border-0 bg-transparent p-0 pt-6 text-center transition-[opacity,translate,scale] duration-200 ease-out active:not-disabled:scale-[0.97] disabled:cursor-default',
      'focus-visible:rounded-2xl focus-visible:outline-3 focus-visible:outline-offset-4 focus-visible:outline-signal',
      closed ? 'opacity-25' : answered && !isRight ? 'opacity-50' : (isOver || isRight) && '-translate-y-1.5')}
    disabled={answered || closed} onClick={onChoose} ref={setNodeRef} type="button">
    <span aria-hidden="true" className="absolute inset-x-0 top-0 h-10">
      {edges.slice(0, kept).map(edge => <span className={cn('absolute top-1 h-9 w-[38%] rounded-md bg-white shadow-[0_1px_4px_rgb(0_0_0/35%)]', edge)} key={edge} />)}
    </span>
    <span className={cn('relative grid min-h-22 content-center rounded-2xl px-2 pt-5 pb-3 shadow-[0_16px_26px_-16px_rgb(0_0_0/85%)] transition-shadow duration-200', look, (isOver || isRight) && 'ring-4 ring-white')}>
      <span aria-hidden="true" className="absolute inset-x-0 top-0 h-2.5 rounded-t-2xl bg-black/20" />
      <span className="font-display text-base leading-tight font-bold text-balance [overflow-wrap:anywhere] hyphens-auto @lg:text-lg" data-no-translate>{label}</span>
    </span>
  </button>;
}
