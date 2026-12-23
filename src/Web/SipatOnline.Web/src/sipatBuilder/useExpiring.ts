import { useEffect, useEffectEvent } from 'react';

/** Clears a passing message some time after it shows; a new one starts the time again. */
export function useExpiring(value: unknown, clear: () => void, milliseconds: number) {
  const expire = useEffectEvent(clear);
  useEffect(() => {
    if (!value) return;
    const timer = window.setTimeout(() => expire(), milliseconds);
    return () => window.clearTimeout(timer);
  }, [value, milliseconds]);
}
