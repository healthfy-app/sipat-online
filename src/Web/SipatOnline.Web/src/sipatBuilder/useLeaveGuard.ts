import { useEffect, useState, type RefObject } from 'react';
import { useNavigate } from 'react-router-dom';

/**
 * Holds the page while the training has unsaved changes: closing the tab asks, and a link of the portal opens a box of
 * its own. Returns where the person tried to go, with the way to close the question.
 */
export function useLeaveGuard(unsaved: boolean, naming: RefObject<Promise<boolean> | null>) {
  const navigate = useNavigate();
  // where the user tried to go while the SIPAT had unsaved changes
  const [leavingTo, setLeavingTo] = useState<string | null>(null);
  useEffect(() => {
    const warn = (event: BeforeUnloadEvent) => { event.preventDefault(); };
    if (unsaved) window.addEventListener('beforeunload', warn);
    // links inside the portal (back link, sidebar) change the page without unloading it: ask before leaving
    const guardLinks = (event: MouseEvent) => {
      if (!unsaved && !naming.current) return;
      if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
      const anchor = (event.target as Element | null)?.closest?.('a[href]') as HTMLAnchorElement | null;
      if (!anchor || anchor.target === '_blank' || anchor.hasAttribute('download')) return;
      const url = new URL(anchor.href, window.location.href);
      if (url.origin !== window.location.origin) return;
      const destination = `${url.pathname}${url.search}${url.hash}`;
      if (destination === `${window.location.pathname}${window.location.search}${window.location.hash}`) return;
      event.preventDefault();
      event.stopPropagation();
      if (unsaved) { setLeavingTo(destination); return; }
      // a new name still on its way: the page opens once it is there, already with it
      void naming.current?.then(saved => { if (saved) navigate(destination); });
    };
    document.addEventListener('click', guardLinks, true);
    return () => {
      window.removeEventListener('beforeunload', warn);
      document.removeEventListener('click', guardLinks, true);
    };
  }, [unsaved, naming, navigate]);
  return [leavingTo, setLeavingTo] as const;
}
