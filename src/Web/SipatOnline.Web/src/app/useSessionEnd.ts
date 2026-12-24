import { useEffect, type Dispatch, type SetStateAction } from 'react';
import { sessionEnded } from '../api';
import { noteSessionEnded } from '../login/sessionNotice';
import type { AppState } from './usePortalBoot';

/** A session that ran out while the portal was open: out to the login page, which says why. */
export function useSessionEnd(setState: Dispatch<SetStateAction<AppState>>) {
  useEffect(() => {
    const ended = () => setState(current => {
      if (current.status !== 'ready' || !current.session) return current;
      noteSessionEnded();
      return { ...current, session: null };
    });
    window.addEventListener(sessionEnded, ended);
    return () => window.removeEventListener(sessionEnded, ended);
  }, [setState]);
}
