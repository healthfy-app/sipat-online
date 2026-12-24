import { useCallback, useEffect, useRef, useState } from 'react';
import { checkPaymentAccount, type PaymentAccount, type PaymentStanding } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';

/** What Asaas says of the account: asked as soon as the tab opens on a connected one, and again by hand. */
export function useAccountStanding(connected: boolean, onChange: (account: PaymentAccount) => void) {
  // the account is read again without it by whoever did not ask Asaas
  const [standing, setStanding] = useState<PaymentStanding | null>(null);
  const [asking, setAsking] = useState(false);
  const [problem, setProblem] = useState('');
  const asked = useRef(false);

  const check = useCallback(async () => {
    setAsking(true); setProblem('');
    try {
      const next = await checkPaymentAccount();
      setStanding(next.standing);
      onChange(next);
    } catch (failure) {
      setProblem(getErrorMessage(failure));
    } finally {
      setAsking(false);
    }
  }, [onChange]);

  useEffect(() => {
    if (!connected || asked.current) return;
    asked.current = true;
    void check();
  }, [connected, check]);

  /** The account as a dialog left it: what was just asked while connecting is not asked again. */
  const settle = (next: PaymentAccount) => {
    asked.current = true;
    if (next.standing || !next.connected) setStanding(next.standing);
  };

  return { standing, asking, problem, check, settle };
}
