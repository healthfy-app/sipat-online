import { useEffect } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import {
  configureCompanyAdministration,
  getCompanyAdministrationId,
  setUploadScope,
  type IdentitySession,
  type TenantBranding,
} from '../api';
import ClosedCompanyScreen from '../access/ClosedCompanyScreen';
import { forgetMyPhoto } from '../learning/MyPhoto';
import { PartnerCompanyBanner, partnerActing } from '../partners/partnerPages';
import { CompanyStrip, companyStripButton } from '../shell/CompanyStrip';
import { learner, management } from '../shell/portalFrame';
import TenantIdentity from '../shell/TenantIdentity';
import { useNewVersionReload } from '../versionWatch';
import { closedSipat } from './closedSipat';
import { administersCompany, companyContextKey, managesCompany } from './companyAccess';
import { PortalMenu } from './PortalMenu';
import { PortalPage } from './PortalPage';
import { portalPlace } from './portalPlace';
import { PortalScopes } from './PortalScopes';
import { useLearningSummary } from './useLearningSummary';
import { usePortalPlan } from './usePortalPlan';
import { useSignOut } from './useSignOut';
import { cn } from '@/lib/utils';

/** The signed-in portal: the menu of who the person is around the page of the address. */
export function ProtectedPortal({
  tenant,
  session,
  onRefreshSession,
  onSignOut,
}: {
  tenant: TenantBranding;
  session: IdentitySession | null;
  onRefreshSession: () => void;
  onSignOut: () => Promise<void>;
}) {
  const location = useLocation();
  const signOut = useSignOut(onSignOut);
  const [learningSummary, setLearningSummary] = useLearningSummary();
  // what the company can do and its plan: the menu shows everything, with a lock on what a plan above has, and the
  // medal by the logo shows the plan
  const manages = !!session && managesCompany(session);
  const administers = !!session && administersCompany(session);
  const plan = usePortalPlan({ manages, administers, onRefreshSession });
  useEffect(() => { onRefreshSession(); }, [location.pathname, onRefreshSession]);
  // videos go to the operation's library or to the company's own, by who is signed in; the upload queue follows it
  // (the operation, while inside a company, sends for that company)
  setUploadScope(session && (!session.can.operate || getCompanyAdministrationId() !== null) ? 'company' : 'platform');
  useEffect(() => { if (location.pathname === '/perfil') forgetMyPhoto(); }, [location.pathname]);
  // a tab left open picks a new version up on the next change of page, instead of showing screens that were replaced
  useNewVersionReload(location.pathname);

  if (!session) {
    return <Navigate to="/login" replace />;
  }

  const place = portalPlace(session, location.pathname, manages);
  const { isLearnerOnly, isPlatformCompanyContext, editing } = place;

  function handleReturnToPlatform() {
    configureCompanyAdministration(null);
    window.sessionStorage.removeItem(companyContextKey);
  }

  const closed = closedSipat(session, plan.closedRefusal, administers);
  if (closed) {
    return <ClosedCompanyScreen accessUntil={closed.accessUntil} certificates company={closed.company ?? tenant.tenantName}
      identity={<TenantIdentity tenant={tenant} logoAlone />} onSignOut={() => void signOut.handleSignOut()} />;
  }

  const frame = isLearnerOnly ? learner : management;

  return (
    <PortalScopes manages={manages} pathname={location.pathname} place={place} plan={plan} session={session} tenant={tenant}>
      <div className={cn(frame.layout, (isPlatformCompanyContext || partnerActing()) && management.companyStrip)} data-portal={isLearnerOnly ? 'learner' : 'management'}>
        {!isLearnerOnly && isPlatformCompanyContext && (
          <CompanyStrip note="Você está agindo em nome desta empresa." who={`Modo operador · Administrando ${tenant.tenantName}`}>
            <a className={companyStripButton} href="/platform" onClick={handleReturnToPlatform}>
              Voltar à plataforma
            </a>
          </CompanyStrip>
        )}
        {partnerActing() && <PartnerCompanyBanner company={tenant.tenantName} />}
        <div className={!isLearnerOnly && editing ? management.editorBody : frame.body}>
          <PortalMenu administers={administers} learningSummary={learningSummary} manages={manages} pathname={location.pathname} place={place} plan={plan} session={session} signOut={signOut} tenant={tenant} />
          <PortalPage className={frame.content} error={signOut.error} isLearnerOnly={isLearnerOnly} manages={manages} pathname={location.pathname} setLearningSummary={setLearningSummary} />
        </div>
      </div>
    </PortalScopes>
  );
}
