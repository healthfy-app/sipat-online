import { useCallback, useLayoutEffect, type MouseEvent } from 'react';
import { useNavigate } from 'react-router-dom';

/*
 * Opening a training, its cover travels from the box to the top of the training's page, and back on the way out. The
 * browser does the moving (View Transitions); where it cannot, and where movement is not welcome, the page just changes.
 */

const travelName = 'training-cover';
/** The training whose cover is on the move, and what to call when the page it goes to is in place. */
let travelling: string | null = null;
let arrive: (() => void) | null = null;

/** The style of a training's cover: only the one on the move has a name (two with the same name would stop the move). */
export const coverOf = (id: string) => (travelling === id ? { viewTransitionName: travelName } : undefined);

/** The click of a link that takes a training's cover along. A click that opens another tab is left alone. */
export function useCoverTravel() {
  const navigate = useNavigate();
  return useCallback((event: MouseEvent<HTMLAnchorElement>, id: string) => {
    if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
    const cover = [...document.querySelectorAll<HTMLElement>('[data-cover]')].find(node => node.dataset.cover === id);
    if (!cover || !document.startViewTransition || window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    event.preventDefault();
    const { pathname, search } = new URL(event.currentTarget.href);
    travelling = id;
    cover.style.viewTransitionName = travelName;
    const journey = document.startViewTransition(() => new Promise<void>(resolve => {
      // the page waits for the next one to be in place, but never for long
      const limit = window.setTimeout(resolve, 600);
      arrive = () => { window.clearTimeout(limit); resolve(); };
      void navigate(`${pathname}${search}`);
    }));
    const settle = () => {
      travelling = null;
      arrive = null;
      for (const node of document.querySelectorAll<HTMLElement>('[data-cover]')) node.style.viewTransitionName = '';
    };
    journey.finished.then(settle, settle);
  }, [navigate]);
}

/** For the page a cover travels to: once what it shows is in place, the cover may land. */
export function useCoverArrival(ready: boolean) {
  useLayoutEffect(() => {
    if (!ready || !arrive) return;
    window.scrollTo({ top: 0, behavior: 'instant' });
    arrive();
    arrive = null;
  }, [ready]);
}
