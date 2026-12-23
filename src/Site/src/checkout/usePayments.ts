import { useCallback, useEffect, useState } from 'react';
import { paymentsState, type PaymentsState } from './payment';

/**
 * The ways to pay, asked when a page of the purchase opens. "Turned off" is an answer of the server, in `payments`;
 * `unreachable` says the question did not get there, and `retry` asks it again.
 */
export function usePayments() {
  const [payments, setPayments] = useState<PaymentsState | null>(null);
  const [unreachable, setUnreachable] = useState(false);
  const [attempt, setAttempt] = useState(0);
  useEffect(() => {
    let current = true;
    paymentsState().then(
      state => { if (current) setPayments(state); },
      () => { if (current) setUnreachable(true); });
    return () => { current = false; };
  }, [attempt]);
  const retry = useCallback(() => { setUnreachable(false); setAttempt(value => value + 1); }, []);
  return { payments, unreachable, retry };
}
