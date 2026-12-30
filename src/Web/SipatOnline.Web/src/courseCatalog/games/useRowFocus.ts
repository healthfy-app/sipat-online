import { useEffect, useRef, useState } from 'react';

/** Takes who is writing a list to the row that was just added to it, once it is on the page. */
export function useRowFocus() {
  const rows = useRef<(HTMLInputElement | null)[]>([]);
  const [asked, setAsked] = useState<number | null>(null);
  useEffect(() => {
    if (asked === null) return;
    rows.current[asked]?.focus();
    setAsked(null);
  }, [asked]);
  return { rowAt: (index: number) => (element: HTMLInputElement | null) => { rows.current[index] = element; }, focusRow: setAsked };
}
