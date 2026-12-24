import { useEffect, useState } from 'react';
import { getPlatformDashboard, type PlatformCompanyOverview } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';
import type { CompanySwitch } from '@/companies/plan/companySwitches';

/** The companies of the platform, and what was done to them or went wrong. */
export function useCompanyList() {
  const [companies, setCompanies] = useState<PlatformCompanyOverview[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  /** Turns something of the company off or back on, then reads the list again. */
  async function change(company: PlatformCompanyOverview, what: CompanySwitch) {
    setError(''); setNotice('');
    try {
      setNotice(await what.turn(company));
      await load();
    } catch (failure) {
      setError(getErrorMessage(failure, what.failure));
    }
  }

  async function load() {
    setError('');
    try {
      setCompanies(await getPlatformDashboard());
    } catch (loadError) {
      setError(getErrorMessage(loadError, 'Não foi possível carregar as empresas.'));
    } finally {
      setIsLoading(false);
    }
  }

  useEffect(() => { void load(); }, []);

  return { companies, isLoading, error, notice, setNotice, change, load };
}
