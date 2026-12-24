import { useEffect, useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { forgetMyPhoto } from '../learning/myPhotoKept';
import { getErrorMessage } from '@/lib/errorMessage';
import { useNewVersionReload } from '../versionWatch';

/** What both portals do around their pages: the session read again as the person moves, a new version picked up, and the way out. */
export function usePortalShell({ onRefreshSession, onSignOut }: { onRefreshSession: () => void; onSignOut: () => Promise<void> }) {
  const navigate = useNavigate();
  const { pathname } = useLocation();
  const [error, setError] = useState('');
  const [isSigningOut, setIsSigningOut] = useState(false);
  useEffect(() => { onRefreshSession(); }, [pathname, onRefreshSession]);
  useEffect(() => { if (pathname === '/perfil') forgetMyPhoto(); }, [pathname]);
  // a tab left open picks a new version up on the next change of page, instead of showing screens that were replaced
  useNewVersionReload(pathname);

  async function handleSignOut() {
    setError('');
    setIsSigningOut(true);
    try {
      await onSignOut();
      navigate('/login', { replace: true });
    } catch (signOutError) {
      setError(getErrorMessage(signOutError));
    } finally {
      setIsSigningOut(false);
    }
  }

  return { pathname, error, isSigningOut, handleSignOut };
}
