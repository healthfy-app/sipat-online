import { useEffect, useState } from 'react';

/**
 * Busy while a button takes the browser to another site. The browser may keep this page as it was and show it again on
 * "back": the button would come back still busy, so it is let go when that happens.
 */
export function useLeaving(): [boolean, (leaving: boolean) => void] {
  const [leaving, setLeaving] = useState(false);
  useEffect(() => {
    const back = (event: PageTransitionEvent) => { if (event.persisted) setLeaving(false); };
    window.addEventListener('pageshow', back);
    return () => window.removeEventListener('pageshow', back);
  }, []);
  return [leaving, setLeaving];
}
