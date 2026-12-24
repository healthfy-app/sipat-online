import { Suspense } from 'react';
import { Navigate, Route, Routes } from 'react-router-dom';
import { configureCompanyAdministration, getCompanyAdministrationId, setUploadScope } from '../api';
import { PartnerCompanyBanner, partnerActing } from '../partners/partnerPages';
import { CompanyStrip, companyStripButton } from '../shell/CompanyStrip';
import { management } from '../shell/portalFrame';
import TenantIdentity from '../shell/TenantIdentity';
import { closedSipat } from './closedSipat';
import { administersCompany, companyContextKey, managesCompany } from './companyAccess';
import { PortalLoading } from './PortalLoading';
import { PortalMenu } from './PortalMenu';
import { PortalPage } from './PortalPage';
import { portalPages } from './portalPages';
import { portalPlace } from './portalPlace';
import type { PortalProps } from './portals';
import { PortalScopes } from './PortalScopes';
import { ClosedCompanyScreen } from './publicLazyPages';
import { usePortalPlan } from './usePortalPlan';
import { usePortalShell } from './usePortalShell';
import { cn } from '@/lib/utils';

/** The portal of who administrates a company, or some units of it, and of the operation: the menu of who the person is around the page of the address. */
export default function ManagementPortal({ tenant, session, onRefreshSession, onSignOut, onTenant }: PortalProps) {
  // what the company can do and its plan: the menu shows everything, with a lock on what a plan above has, and the
  // medal by the logo shows the plan
  const manages = managesCompany(session);
  const administers = administersCompany(session);
  const plan = usePortalPlan({ manages, administers, onRefreshSession });
  const { pathname, signOut } = usePortalShell({ onRefreshSession, onSignOut });
  // videos go to the operation's library or to the company's own, by who is signed in; the upload queue follows it
  // (the operation, while inside a company, sends for that company)
  setUploadScope(!session.can.operate || getCompanyAdministrationId() !== null ? 'company' : 'platform');

  const place = portalPlace(session, pathname, manages);
  const { isPlatformCompanyContext, editing } = place;

  function handleReturnToPlatform() {
    configureCompanyAdministration(null);
    window.sessionStorage.removeItem(companyContextKey);
  }

  const closed = closedSipat(session, plan.closedRefusal, administers);
  if (closed) {
    return <Suspense fallback={<PortalLoading />}>
      <ClosedCompanyScreen accessUntil={closed.accessUntil} certificates company={closed.company ?? tenant.tenantName}
        identity={<TenantIdentity tenant={tenant} logoAlone />} onSignOut={() => void signOut.handleSignOut()} />
    </Suspense>;
  }

  const frame = (
    <PortalScopes manages={manages} pathname={pathname} place={place} plan={plan} session={session} tenant={tenant}>
      <div className={cn(management.layout, (isPlatformCompanyContext || partnerActing()) && management.companyStrip)} data-portal="management">
        {isPlatformCompanyContext && (
          <CompanyStrip note="Você está agindo em nome desta empresa." who={`Modo operador · Administrando ${tenant.tenantName}`}>
            <a className={companyStripButton} href="/platform" onClick={handleReturnToPlatform}>
              Voltar à plataforma
            </a>
          </CompanyStrip>
        )}
        {partnerActing() && <PartnerCompanyBanner company={tenant.tenantName} />}
        <div className={editing ? management.editorBody : management.body}>
          <PortalMenu administers={administers} manages={manages} pathname={pathname} place={place} plan={plan} session={session} signOut={signOut} tenant={tenant} />
          <PortalPage error={signOut.error} manages={manages} pathname={pathname} />
        </div>
      </div>
    </PortalScopes>
  );

  return <Routes>
    <Route element={frame}>{portalPages({ tenant, session, onTenant })}</Route>
    <Route path="*" element={<Navigate to="/" replace />} />
  </Routes>;
}
