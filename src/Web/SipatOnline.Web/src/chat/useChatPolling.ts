import { useEffect, useRef } from 'react';

/** How often a tab nobody looks at asks, when it is the one that sounds. */
const HIDDEN_EVERY = 5 * 60_000;
/** Coming back to the tab asks at once, unless it asked this recently. */
const BACK_AFTER = 5_000;

/**
 * Asks the server for the chat at once, then every `every` ms while the tab is in sight. With the tab hidden only the
 * tab that sounds (`leads`: one per browser, however many tabs are open) keeps asking, far less often and only while the
 * sound is on: the chord of a new message is the one reason to ask from a tab nobody looks at. Coming back to a tab asks at once.
 */
export function useChatPolling(refresh: () => unknown, every: number, listening: boolean, leads: () => boolean) {
  // read when the time comes: turning the sound on or off does not ask again
  const heard = useRef(listening);
  heard.current = listening;
  useEffect(() => {
    let last = 0;
    const ask = () => { last = Date.now(); void refresh(); };
    ask();
    const timer = window.setInterval(() => {
      // just asked on coming back to the tab: this turn is skipped
      if (Date.now() - last < every / 2) return;
      if (!document.hidden || (heard.current && leads() && Date.now() - last >= HIDDEN_EVERY)) ask();
    }, every);
    const back = () => { if (!document.hidden && Date.now() - last > BACK_AFTER) ask(); };
    document.addEventListener('visibilitychange', back);
    return () => {
      window.clearInterval(timer);
      document.removeEventListener('visibilitychange', back);
    };
  }, [refresh, every, leads]);
}
