import { useState } from 'react';

/**
 * Calls `reset` in the very render where one of `keys` changes (React's "adjusting state while rendering"): a list that
 * goes back to its first page when the unit changes asks the server once, with the first page, instead of asking with the
 * old page in an effect and again after an effect sets it to zero. `reset` may only set state of the same component.
 */
export function useResetOn(keys: readonly unknown[], reset: () => void) {
  const [seen, setSeen] = useState(keys);
  if (keys.length !== seen.length || keys.some((key, index) => !Object.is(key, seen[index]))) {
    setSeen(keys);
    reset();
  }
}
