import type { MouseEvent } from 'react';

/** The name of what a line is about, as the button that opens it: it reads as the text it is, and says it opens under the pointer. */
export const rowName = 'm-0 block w-full cursor-pointer rounded-sm border-0 bg-transparent p-0 text-left text-foreground [font:inherit] underline-offset-2 hover:[&_strong]:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring';

/** A click anywhere on a line opens it, except on what already does something of its own. */
export function openRow(event: MouseEvent<HTMLElement>, open: () => void) {
  if (!(event.target as HTMLElement).closest('a, button, input, label, select')) open();
}
