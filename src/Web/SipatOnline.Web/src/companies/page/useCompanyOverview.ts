import { useEffect, useState } from 'react';
import type { PlatformCompanyOverview } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';
import { readCompany } from '@/companies/oneCompany';

/** The company of the page as the operation sees it; `refresh` reads it again, after something of it changed. */
export function useCompanyOverview(companyId: string) {
  const [overview, setOverview] = useState<PlatformCompanyOverview | null>(null);
  const [summaryError, setSummaryError] = useState('');
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    let current = true;
    setSummaryError('');
    readCompany(companyId)
      .then((company) => { if (current) setOverview(company); })
      .catch((loadError) => {
        if (!current) return;
        setOverview(null);
        setSummaryError(getErrorMessage(loadError, 'Não foi possível carregar os dados da empresa.'));
      });
    return () => { current = false; };
  }, [companyId, refreshKey]);

  return { overview, summaryError, refresh: () => setRefreshKey((value) => value + 1) };
}
