import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';
import { whole } from '@/lib/format';

interface Opens {
  onOpen: () => void;
  /** What opens, for the pointer and for who hears the page. */
  says?: string;
  /** When what it opens is a list that is already on the page: whether that list is showing only them. */
  pressed?: boolean;
  className?: string;
}

/** Words of a page that open what they count, in the colour of what can be opened. */
export function DrillText({ onOpen, says = 'Ver quem são', pressed, className, children }: Opens & { children: ReactNode }) {
  return (
    <button
      aria-pressed={pressed}
      className={cn(
        'relative m-0 inline min-h-0 cursor-pointer border-0 bg-transparent p-0 text-left text-primary tabular-nums [font:inherit] underline-offset-2 hover:underline',
        // what is written is small, and the finger is not
        'after:absolute after:-inset-x-2 after:-inset-y-2.5',
        'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
        pressed && 'font-semibold underline',
        className,
      )}
      onClick={onOpen}
      title={says}
      type="button"
    >
      {children}
    </button>
  );
}

/** A number that opens what it counts. With nothing in it, it is a number like any other. */
export function DrillNumber({ value, children = whole(value), ...opens }: Opens & {
  value: number; /** How the number is written, when it is not as a plain count. */ children?: ReactNode;
}) {
  return value === 0 ? <span className={opens.className}>{children}</span> : <DrillText {...opens}>{children}</DrillText>;
}
