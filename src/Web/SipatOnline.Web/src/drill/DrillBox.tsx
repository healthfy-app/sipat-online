import { cn } from '@/lib/utils';

/**
 * A button spread over a box of numbers: all of the box opens what it counts, and the box keeps its own words and look.
 * It goes inside the value, and the box is `relative`. `pressed`, as in `DrillText`.
 */
export function DrillBox({ label, onOpen, says = 'Ver quem são', pressed, className }: { label: string; onOpen: () => void; says?: string; pressed?: boolean; className?: string }) {
  return (
    <button
      aria-pressed={pressed}
      className={cn('absolute inset-0 m-0 min-h-0 cursor-pointer rounded-[inherit] border-0 bg-transparent p-0 ring-inset transition-shadow duration-150 hover:ring-2 hover:ring-current/35 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-current',
        pressed && 'ring-2 ring-current/60 hover:ring-current/60', className)}
      onClick={onOpen}
      title={says}
      type="button"
    >
      <span className="sr-only">{label}</span>
    </button>
  );
}
