import { useEffect, useState, type ReactNode } from 'react';
import { useParams } from 'react-router-dom';
import { configureCompanyAdministration } from '@/api';

/**
 * Lets the operator use the company's own administration screens from inside the company workspace: while it is on screen,
 * the calls to the company's /api/admin routes carry the company. Leaving the workspace clears it.
 */
export default function CompanyContext({ children }: { children: (companyId: string) => ReactNode }) {
  const { companyId = '' } = useParams<{ companyId: string }>();
  // the company the calls are set for: until it is the one of the address the pages are not there, so none keeps what it read of another
  const [ready, setReady] = useState<string | null>(null);

  useEffect(() => {
    configureCompanyAdministration(companyId);
    setReady(companyId);
    return () => { configureCompanyAdministration(null); setReady(null); };
  }, [companyId]);

  return ready === companyId ? <>{children(companyId)}</> : null;
}
