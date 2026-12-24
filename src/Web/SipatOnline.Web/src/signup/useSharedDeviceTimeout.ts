import { useEffect, useState } from 'react';
import { isSharedDevice } from './draft';

/** On a device several people use, the badge of one does not stay on screen for the next. */
const sharedSeconds = 60;

/** The seconds left, on such a device, until the screen goes back to the start by itself (`onTimeout`). */
export function useSharedDeviceTimeout(onTimeout: () => void) {
  const shared = isSharedDevice();
  const [left, setLeft] = useState(sharedSeconds);
  useEffect(() => {
    if (!shared) return;
    const timer = window.setInterval(() => setLeft(value => value - 1), 1000);
    return () => window.clearInterval(timer);
  }, [shared]);
  useEffect(() => { if (shared && left <= 0) onTimeout(); }, [shared, left, onTimeout]);
  return { shared, left };
}
