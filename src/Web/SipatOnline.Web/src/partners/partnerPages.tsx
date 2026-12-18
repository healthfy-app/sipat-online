import { lazy, Suspense, useEffect, type ReactElement } from 'react';
import { Navigate, Route } from 'react-router-dom';
import { configureCompanyAdministration, getCompanyAdministrationId, getTenantBranding, type IdentitySession, type TenantBranding } from '@/api';
import LoadingState from '@/LoadingState';
import { reloadForNewVersion } from '@/lib/newVersion';
import { leavePartnerCompany, resells } from './partnerMode';
import PartnerPortal from './PartnerPortal';

const PartnerHomePage = lazy(() => import('./PartnerHomePage').catch(reloadForNewVersion));
const PartnerIdentityPage = lazy(() => import('./PartnerIdentityPage').catch(reloadForNewVersion));

export { default as PartnerCompanyBanner } from './PartnerCompanyBanner';
export { partnerActing, partnerCompanyKey, resells, restorePartnerCompany } from './partnerMode';

/**
 * On the partner's address, the look of the company its manager left open, or the partner's own. Who is not a manager
 * of it (nobody signed in) is in no company.
 */
export async function partnerPortalTenant(portal: TenantBranding, session: IdentitySession | null): Promise<TenantBranding> {
  if (!getCompanyAdministrationId()) return portal;
  // a company that is no longer the partner's (or no longer active) answers 404: back to the partner's panel
  if (resells(session)) return getTenantBranding().catch(() => { leavePartnerCompany(); return portal; });
  configureCompanyAdministration(null);
  return portal;
}

/** Inside a company, the partner's own pages are the way back out of it. */
function OutOfCompany({ children }: { children: ReactElement }) {
  const inside = getCompanyAdministrationId() !== null;
  useEffect(() => { if (inside) leavePartnerCompany(); }, [inside]);
  return inside ? <LoadingState>Voltando ao painel...</LoadingState> : children;
}

/**
 * The partner's own pages, on its own address and without the side menu: the companies and its look. Only its
 * managers see them; anybody else goes to the start.
 */
export function partnerPages({ tenant, session, onSignOut, onSaved }: {
  tenant: TenantBranding;
  session: IdentitySession | null;
  onSignOut: () => Promise<void>;
  onSaved: (tenant: TenantBranding) => void;
}) {
  const page = (content: ReactElement) => (session && resells(session) && tenant.partnerPortal
    ? <OutOfCompany><PartnerPortal onSignOut={onSignOut} session={session} tenant={tenant}>
      <Suspense fallback={<LoadingState>Carregando...</LoadingState>}>{content}</Suspense>
    </PartnerPortal></OutOfCompany>
    : <Navigate replace to="/" />);
  return <>
    <Route element={page(<PartnerHomePage logo={tenant.logoReference} />)} path="/parceiro" />
    <Route element={page(<PartnerIdentityPage onSaved={onSaved} tenant={tenant} />)} path="/parceiro/identidade" />
  </>;
}
