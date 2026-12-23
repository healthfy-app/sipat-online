import { useEffect, type Dispatch, type SetStateAction } from 'react';
import { getTenantBranding } from '../api';
import { clearCompanyAdministration } from './companyAccess';
import type { AppState } from './usePortalBoot';

/**
 * The operation's portal painted as a company (the operator was inside one) and nobody signed in any more (the
 * session ended): the login is the operation's own, so the company is left and the operation's look comes back.
 */
export function useStrandedCompany(state: AppState, setState: Dispatch<SetStateAction<AppState>>) {
  const stranded = state.status === 'ready' && state.platformPortal && !state.session && state.tenant.tenantKey !== 'platform';
  useEffect(() => {
    if (!stranded) return;
    let active = true;
    clearCompanyAdministration();
    getTenantBranding().then(tenant => {
      if (active) setState(current => (current.status === 'ready' ? { ...current, tenant } : current));
    }, () => undefined);
    return () => { active = false; };
  }, [stranded, setState]);
}
