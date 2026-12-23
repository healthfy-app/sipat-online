import { useEffect, useMemo, useRef } from 'react';
import { ApiError } from '@/api/apiError';

/** How long after a read that failed it is tried again. */
export const RETRY = 5_000;

// the same question would get the same refusal: who lost the session or the permission is not asked again and again
const permanent = (failure: unknown) => failure instanceof ApiError && [401, 403, 404].includes(failure.status);

/**
 * Reads once more, a few seconds from now, unless the failure is for good (a network's or a server's is not). A hidden page asks nothing: it reads as soon as it comes back to the eyes.
 * Returns how to give up.
 */
export function retryLater(read: () => void, failure: unknown): () => void {
  if (permanent(failure)) return () => undefined;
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
    again: (read: () => void, failure: unknown) => {
      pending.current?.();
      if (!gone.current) pending.current = retryLater(read, failure);
    },
  }), []);
  useEffect(() => {
    gone.current = false;
    return () => { gone.current = true; retry.cancel(); };
  }, [retry]);
  return retry;
}
