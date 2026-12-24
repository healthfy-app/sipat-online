import { useEffect, useState } from 'react';
import {
  ApiError,
  companyClosedCode,
  configureCompanyAdministration,
  getSession,
  getTenantBranding,
  type IdentitySession,
  type TenantBranding,
} from '../api';
import { partnerPortalTenant, restorePartnerCompany } from '../partners/partnerPages';
import { companyContextKey } from './companyAccess';
import { bringPortal } from './portals';
import { getErrorMessage } from '@/lib/errorMessage';

export type AppState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'closed'; accessUntil?: string; company?: string; tenant: TenantBranding | null }
  | { status: 'ready'; tenant: TenantBranding; session: IdentitySession | null; platformPortal: boolean };

/** Whose address this is and who is signed in, asked once as the portal opens. */
export function usePortalBoot() {
  const [state, setState] = useState<AppState>({ status: 'loading' });

  useEffect(() => {
    let active = true;

    async function initialize() {
      let seen: TenantBranding | null = null;
      try {
        configureCompanyAdministration(null);
        const portalTenant = await getTenantBranding();
        seen = portalTenant;
        // whose address this is comes from the server, not from the look: the operation's address painted as a company
        // still signs in as the operation (taken for a company's, it refused the operator and hid a session that was on)
        const platformPortal = portalTenant.platformPortal ?? portalTenant.tenantKey === 'platform';
        if (portalTenant.partnerPortal) restorePartnerCompany();
        const session = await getSession(platformPortal);
        let tenant = portalTenant.partnerPortal ? await partnerPortalTenant(portalTenant, session) : portalTenant;
        if (platformPortal && session?.can.operate &&
            window.location.pathname.startsWith('/admin/')) {
          const companyId = new URLSearchParams(window.location.search).get('companyId')
            ?? sessionStorage.getItem(companyContextKey);
          if (companyId) {
            configureCompanyAdministration(companyId);
            tenant = await getTenantBranding();
            sessionStorage.setItem(companyContextKey, companyId);
          }
        }
        if (session) await bringPortal(session);
        if (active) {
          setState({ status: 'ready', tenant, session, platformPortal });
        }
      } catch (error) {
        // an old session of a company whose SIPAT is over: the server refuses the session itself; say why instead of "unavailable"
        if (active && error instanceof ApiError && error.code === companyClosedCode) {
          setState({ status: 'closed', accessUntil: error.accessUntil, company: error.company, tenant: seen });
          return;
        }
        if (active) {
          setState({
            status: 'error',
            message:
              error instanceof ApiError && error.status === 404
                ? 'Não encontramos uma empresa ativa para este endereço.'
                : getErrorMessage(error),
          });
        }
      }
    }

    void initialize();
    return () => {
      active = false;
    };
  }, []);

  return [state, setState] as const;
}
