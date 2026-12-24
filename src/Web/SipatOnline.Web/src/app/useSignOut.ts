import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { getErrorMessage } from '@/lib/errorMessage';

/** Signing out from inside the portal: to the login page, or saying why it did not work. */
export function useSignOut(onSignOut: () => Promise<void>) {
  const navigate = useNavigate();
  const [error, setError] = useState('');
  const [isSigningOut, setIsSigningOut] = useState(false);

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

  return { error, isSigningOut, handleSignOut };
}
