import { useEffect, useRef } from 'react';
import { KEEP_FOR, type Draft, type Sent } from './draft';

/** Left halfway, on a device that may be of everyone: the form empties itself before the next person gets to it. */
export function useLeftHalfway(draft: Draft, password: string, sent: Sent | null, startOver: () => void) {
  const leftHalfway = useRef(startOver);
  leftHalfway.current = startOver;
  useEffect(() => {
    if (sent || (password === '' && Object.values(draft).every(value => !value))) return;
    const timer = window.setTimeout(() => leftHalfway.current(), KEEP_FOR);
    return () => window.clearTimeout(timer);
  }, [draft, password, sent]);
}
