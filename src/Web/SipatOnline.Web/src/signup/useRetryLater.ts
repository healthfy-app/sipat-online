import { useEffect, useMemo, useRef } from 'react';

/** How long after a read that failed it is tried again. */
export const RETRY = 5_000;

/**
 * Reads once more, a few seconds from now. A hidden page asks nothing: it reads as soon as it comes back to the eyes.
 * Returns how to give up.
 */
export function retryLater(read: () => void): () => void {
  const back = () => { if (!document.hidden) { stop(); read(); } };
  const timer = window.setTimeout(() => {
    if (document.hidden) document.addEventListener('visibilitychange', back);
    else read();
  }, RETRY);
  function stop() {
    window.clearTimeout(timer);
    document.removeEventListener('visibilitychange', back);
  }
  return stop;
}

/**
 * The one retry pending of a reading of this screen: `again` when it fails, `cancel` when another reading starts.
 * Nothing is read after the screen is gone, even by a failure that arrives then.
 */
export function useRetryLater() {
  const pending = useRef<() => void>(undefined);
  const gone = useRef(false);
  const retry = useMemo(() => ({
    cancel: () => pending.current?.(),
    again: (read: () => void) => {
      pending.current?.();
      if (!gone.current) pending.current = retryLater(read);
    },
  }), []);
  useEffect(() => {
    gone.current = false;
    return () => { gone.current = true; retry.cancel(); };
  }, [retry]);
  return retry;
}
