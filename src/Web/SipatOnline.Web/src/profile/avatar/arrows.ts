import type { KeyboardEvent } from 'react';

const steps: Partial<Record<string, number>> = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 };

/**
 * The keys of a group where one is chosen (tabs, radio buttons): it is one stop for Tab, and inside it the arrows go from
 * one to the next, choosing it, and Home and End go to the first and to the last.
 */
export function chooseWithArrows(event: KeyboardEvent<HTMLElement>) {
  // with one of these it is a key of the browser: Alt and the left arrow go back a page
  if (event.altKey || event.ctrlKey || event.metaKey) return;
  const all = [...event.currentTarget.querySelectorAll<HTMLElement>('[role="tab"], [role="radio"]')];
  const at = all.findIndex(one => one === event.target);
  if (at < 0) return;
  const step = steps[event.key];
  const next = step ? all[(at + step + all.length) % all.length] : event.key === 'Home' ? all[0] : event.key === 'End' ? all.at(-1) : null;
  if (!next) return;
  event.preventDefault();
  next.focus();
  next.click();
}
