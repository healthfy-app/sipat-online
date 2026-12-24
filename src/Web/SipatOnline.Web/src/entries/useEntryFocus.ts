import { useEffect, useRef } from 'react';

/**
 * The card changes groups, or tabs, and the button that was pressed goes with it: the keyboard goes on from the status
 * that changed or, when the card left this tab, from the tab.
 */
export function useEntryFocus(book: unknown) {
  const list = useRef<HTMLDivElement>(null);
  const changed = useRef('');
  useEffect(() => {
    const status = changed.current;
    changed.current = '';
    if (!status || document.activeElement !== document.body) return;
    (document.getElementById(status) ?? list.current?.querySelector<HTMLElement>('[role="tabpanel"][data-state="active"]'))?.focus({ preventScroll: true });
  }, [book]);
  const follow = (status: string) => { changed.current = status; };
  return { list, follow };
}
