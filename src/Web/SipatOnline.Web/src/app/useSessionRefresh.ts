import { useCallback, useRef, type Dispatch, type SetStateAction } from 'react';
import { getSession } from '../api';
import type { AppState } from './usePortalBoot';

/** How old what the server said about who is signed in may be before it is asked again. */
const sessionAge = 5 * 60 * 1000;

/**
 * A unit delegated (or taken) while they are in: read again when they change page or come back to the tab, at most
 * every few minutes, so the menu follows without anyone signing in again. `justRead`: they have just signed in.
 */
export function useSessionRefresh(setState: Dispatch<SetStateAction<AppState>>) {
  const sessionReadAt = useRef(Date.now());
  const refreshSession = useCallback(() => {
    if (Date.now() - sessionReadAt.current < sessionAge) return;
    sessionReadAt.current = Date.now();
    getSession(false).then(session => {
      // null: the server no longer knows them, and the portal sends them to sign in again
      setState(current => (current.status === 'ready' && current.session && JSON.stringify(current.session) !== JSON.stringify(session) ? { ...current, session } : current));
    }, () => undefined);
  }, [setState]);
  const justRead = useCallback(() => { sessionReadAt.current = Date.now(); }, []);
  return { refreshSession, justRead };
}
