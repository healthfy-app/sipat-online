import { useEffect, useRef } from 'react';
import type { Place } from './chatPlace';

/** The open panel: Escape closes it, and the place that opens takes the keyboard, unless something in it already asked for it. */
export function useChatPanel(open: boolean, close: () => void, path: Place[]) {
  useEffect(() => {
    if (!open) return;
    const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape') close(); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open, close]);

  const panel = useRef<HTMLElement>(null);
  useEffect(() => { if (open && !panel.current?.contains(document.activeElement)) panel.current?.focus({ preventScroll: true }); }, [open, path]);
  return panel;
}
