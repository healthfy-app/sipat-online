import { useState } from 'react';
import { getErrorMessage } from './errorMessage';

/**
 * One thing sent at a time: `busy` while it goes, and in `error` what was refused, to be said where the person is. What comes
 * after it worked (closing the dialog, reading the list again) goes inside the `work` too, so that the button only comes back
 * when all of it is done. `otherwise` is what to say when the failure has no words of its own. Answers whether it worked.
 */
export function useSending(say: (failure: unknown, otherwise?: string) => string = getErrorMessage) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function send(work: () => Promise<unknown>, otherwise?: string): Promise<boolean> {
    setBusy(true);
    setError('');
    try {
      await work();
      return true;
    } catch (failure) {
      setError(say(failure, otherwise));
      return false;
    } finally {
      setBusy(false);
    }
  }

  return { busy, error, setError, send };
}
