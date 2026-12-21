import { useEffect, useState } from 'react';

/**
 * The value once it stops changing for `delay` ms: a search box filters when the typing pauses, not at every key. Empty
 * comes at once, so "Limpar" does not wait.
 */
export function useDebounced<T>(value: T, delay = 250): T {
  const [settled, setSettled] = useState(value);
  useEffect(() => {
    if (value === '') { setSettled(value); return undefined; }
    const timer = window.setTimeout(() => setSettled(value), delay);
    return () => window.clearTimeout(timer);
  }, [value, delay]);
  return settled;
}
