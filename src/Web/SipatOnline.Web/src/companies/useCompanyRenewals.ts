import { useEffect, useState } from 'react';
import { getCompanyRenewals, type CompanyRenewals } from '@/api';
import { getErrorMessage } from '@/courseEditor/courseFormat';

/**
 * Each time the company was opened again and the latest changes of its last day, read again whenever `version` changes
 * (after a move). The failure is the server's words, to be shown; the history stays null until it is read.
 */
export function useCompanyRenewals(companyId: string, version: number): { history: CompanyRenewals | null; failure: string } {
  const [history, setHistory] = useState<CompanyRenewals | null>(null);
  const [failure, setFailure] = useState('');
  useEffect(() => {
    let current = true;
    setFailure('');
    getCompanyRenewals(companyId).then(found => { if (current) setHistory(found); }, (error: unknown) => { if (current) setFailure(getErrorMessage(error)); });
    return () => { current = false; };
  }, [companyId, version]);
  return { history, failure };
}
