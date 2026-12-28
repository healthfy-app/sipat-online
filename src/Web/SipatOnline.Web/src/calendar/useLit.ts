import { useCallback, useEffect, useRef, useState } from 'react';

/**
 * The company in focus on the calendar. It lights up a moment after the pointer rests on it and goes out a moment after
 * the pointer leaves, so sweeping over the lines does not make the calendar blink.
 */
export function useLit(): [string | null, (company: string | null) => void] {
  const [lit, setLit] = useState<string | null>(null);
  const waiting = useRef(0);
  const light = useCallback((company: string | null) => {
    window.clearTimeout(waiting.current);
    waiting.current = window.setTimeout(() => setLit(company), company ? 90 : 180);
  }, []);
  useEffect(() => () => window.clearTimeout(waiting.current), []);
  return [lit, light];
}
