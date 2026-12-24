import { useEffect } from 'react';
import { useLocation } from 'react-router-dom';
import { forgetMyPhoto } from '../learning/myPhotoKept';
import { useNewVersionReload } from '../versionWatch';
import { useSignOut } from './useSignOut';

/** What both portals do around their pages: the session read again as the person moves, a new version picked up, and the way out. */
export function usePortalShell({ onRefreshSession, onSignOut }: { onRefreshSession: () => void; onSignOut: () => Promise<void> }) {
  const { pathname } = useLocation();
  const signOut = useSignOut(onSignOut);
  useEffect(() => { onRefreshSession(); }, [pathname, onRefreshSession]);
  useEffect(() => { if (pathname === '/perfil') forgetMyPhoto(); }, [pathname]);
  // a tab left open picks a new version up on the next change of page, instead of showing screens that were replaced
  useNewVersionReload(pathname);
  return { pathname, signOut };
}
