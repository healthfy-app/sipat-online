import { useDraggable } from '@dnd-kit/core';
import { cn } from '@/lib/utils';

const tile = 'min-h-13 max-w-full items-center justify-center rounded-2xl px-5 py-2 text-center font-display text-lg leading-tight font-bold [overflow-wrap:anywhere]';

/** A word to be put in the sentence: dragged into it or tapped. */
export function WordTile({ id, text, state, onChoose }: { id: string; text: string; state: 'idle' | 'gone' | 'wrong' | 'dim'; onChoose: () => void }) {
  const { setNodeRef, listeners, isDragging } = useDraggable({ id, disabled: state !== 'idle' });
  return <button className={cn(tile, 'm-0 inline-flex touch-none border-0 bg-white text-forest-deep shadow-[0_14px_24px_-16px_rgb(0_0_0/85%)] select-none transition-[translate,scale,opacity,box-shadow] duration-150 ease-out',
      'focus-visible:outline-3 focus-visible:outline-offset-3 focus-visible:outline-signal',
      state === 'idle' ? 'cursor-grab hover:-translate-y-0.5 hover:ring-3 hover:ring-signal active:scale-[0.97] active:cursor-grabbing' : 'cursor-default',
      (isDragging || state === 'gone') && 'opacity-0', state === 'dim' && 'opacity-45', state === 'wrong' && 'bg-coral-51 text-danger ring-3 ring-coral-162')}
    data-no-translate disabled={state !== 'idle'} onClick={onChoose} ref={setNodeRef} type="button" {...listeners}>{text}</button>;
}

/** The same word in the hand. */
export function CarriedWord({ text }: { text: string }) {
  return <span className={cn(tile, 'absolute top-1/2 left-1/2 flex w-max -translate-1/2 -rotate-3 bg-white text-forest-deep shadow-[0_26px_40px_-16px_rgb(0_0_0/80%)] ring-3 ring-signal')} data-no-translate>{text}</span>;
}
