import { useCallback, useEffect, useRef } from 'react';

/** How often the catalog is asked again while a video sent from a day is being prepared. */
const PREPARING_EVERY = 8_000;

/**
 * Asks the board's catalog again: on coming back to the tab (from the video editor, opened in another one) and, while a
 * video is being prepared, every few seconds with the tab in sight. The answer asked for last is the one that shows:
 * an older one that arrives after it (a slow network) is dropped, so a video just made ready does not vanish again.
 * A failure reaches whoever called it; the refreshes it makes on its own let it go and try again on the next turn.
 */
export function useCatalogRefresh<T>(fetchContent: () => Promise<T>, applyContent: (content: T) => void, preparing: boolean) {
  const turn = useRef(0);
  const refresh = useCallback(async () => {
    const mine = ++turn.current;
    const content = await fetchContent();
    if (mine === turn.current) applyContent(content);
  }, [applyContent, fetchContent]);

  useEffect(() => {
    const back = () => { if (document.visibilityState === 'visible') void refresh().catch(() => undefined); };
    document.addEventListener('visibilitychange', back);
    return () => document.removeEventListener('visibilitychange', back);
  }, [refresh]);

  useEffect(() => {
    if (!preparing) return;
    const timer = window.setInterval(() => { if (!document.hidden) void refresh().catch(() => undefined); }, PREPARING_EVERY);
    return () => window.clearInterval(timer);
  }, [preparing, refresh]);

  return refresh;
}
