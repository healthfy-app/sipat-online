import { Suspense, useEffect, useState } from 'react';
import { Navigate, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  configureCompanyAdministration,
  getCompanyAdministrationId,
  isInsideCompany,
  setUploadScope,
  type IdentitySession,
  type TenantBranding,
} from '../api';
import AccessStrip from '../access/AccessStrip';
import ClosedCompanyScreen from '../access/ClosedCompanyScreen';
import { isCompanyPanelMode } from '../companies/companyContextMode';
import { PageBoundary } from '../components/ErrorBoundary';
import { forgetMyPhoto } from '../learning/MyPhoto';
import LoadingState from '../LoadingState';
import { PartnerCompanyBanner, partnerActing } from '../partners/partnerPages';
import { PlanProvider } from '../plans/PlanContext';
import { ErrorNote } from '../components/ui/error-note';
import { CompanyStrip, companyStripButton } from '../shell/CompanyStrip';
import { learner, management } from '../shell/portalFrame';
import TenantIdentity from '../shell/TenantIdentity';
import { UnitScopeProvider } from '../trainings/unitScope';
import { useNewVersionReload } from '../versionWatch';
import { administersCompany, companyContextKey, managesCompany } from './companyAccess';
import { LearnerSidebar } from './LearnerSidebar';
import { ChatWidget } from './lazyPages';
import { PortalSidebar } from './PortalSidebar';
import { SidebarNav } from './SidebarNav';
import { useLearningSummary } from './useLearningSummary';
import { usePortalPlan } from './usePortalPlan';
import { getErrorMessage } from '@/lib/errorMessage';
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
  const navigate = useNavigate();
  const location = useLocation();
  const [error, setError] = useState('');
  const [isSigningOut, setIsSigningOut] = useState(false);
  const [learningSummary, setLearningSummary] = useLearningSummary();
  // what the company can do and its plan: the menu shows everything, with a lock on what a plan above has, and the
  // medal by the logo shows the plan
  const manages = !!session && managesCompany(session);
  const administers = !!session && administersCompany(session);
  const { capabilities, planSettled, closedRefusal } = usePortalPlan({ manages, administers, onRefreshSession });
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

  const isLearnerOnly = session.can.learn && !manages && !session.can.operate;
  // a coordinator: everything of the company's pages is of their units, and of no other
  const mine = manages && !session.can.wholeCompany;
  // "Meus treinamentos" holds the list, the page of a training and the page of one of its days
  const inTrainings = /^\/learning(\/(treinamentos|tracks)\/.*)?$/.test(location.pathname);
  const isPlatformOperator = session.can.operate;
  const companyWorkspaceId = /^\/platform\/companies\/([^/]+)/.exec(location.pathname)?.[1] ?? null;
  // inside the company workspace the operator keeps the workspace menu, even though the company is set for the calls to its admin routes
  const isPlatformCompanyContext = isCompanyPanelMode(isPlatformOperator, location.pathname, getCompanyAdministrationId());
  // the pages of one company (its administrator's, or the operation's while it looks at a company): they follow the unit chosen at the top
  const companyPages = isPlatformOperator
    ? isPlatformCompanyContext ? location.pathname.startsWith('/admin') : companyWorkspaceId !== null
    : manages && location.pathname.startsWith('/admin');
  const unitScopeCompany = isPlatformOperator ? (isPlatformCompanyContext ? getCompanyAdministrationId() : companyWorkspaceId) : null;

  async function handleSignOut() {
    setError('');
    setIsSigningOut(true);
    try {
      await onSignOut();
      navigate('/login', { replace: true });
    } catch (signOutError) {
      setError(getErrorMessage(signOutError));
    } finally {
      setIsSigningOut(false);
    }
  }

  function handleReturnToPlatform() {
    configureCompanyAdministration(null);
    window.sessionStorage.removeItem(companyContextKey);
  }

  // the SIPAT is over, as the session says or as a refusal just said: who does not administrate keeps only their certificates
  if ((closedRefusal || session.closedUntil) && !administers && !session.can.operate) {
    return <ClosedCompanyScreen accessUntil={closedRefusal?.accessUntil ?? session.closedUntil} certificates company={closedRefusal?.company ?? tenant.tenantName}
      identity={<TenantIdentity tenant={tenant} logoAlone />} onSignOut={() => void handleSignOut()} />;
  }

  // the same links serve the desktop sidebar and the phone menu
  const sidebarNav = <SidebarNav tenant={tenant} session={session} pathname={location.pathname} manages={manages} administers={administers} mine={mine}
    isPlatformOperator={isPlatformOperator} isPlatformCompanyContext={isPlatformCompanyContext} companyWorkspaceId={companyWorkspaceId}
    companyPages={companyPages} capabilities={capabilities} planSettled={planSettled} />;

  const frame = isLearnerOnly ? learner : management;
  // the course editor takes the whole screen
  const editing = /^\/platform\/courses\/[^/]+\/edit$/.test(location.pathname);

  return (
    // the operation's own pages are held by no plan, not even while they look at one company
    <PlanProvider buys={!mine} operator={isPlatformOperator} capabilities={isPlatformOperator && !isPlatformCompanyContext ? null : capabilities} companyName={tenant.tenantName} settled={planSettled || !manages}>
    <UnitScopeProvider companyId={isPlatformOperator && !isPlatformCompanyContext ? companyWorkspaceId ?? undefined : undefined} enabled={companyPages} mine={mine}
      reaches={mine ? session.coordinates.map(unit => unit.id).join() : undefined} scopeKey={unitScopeCompany ? `company:${unitScopeCompany}` : tenant.tenantKey}>
    {/* the chat: for the people of a company, and for the operation while it is inside one */}
    {(!isPlatformOperator || isInsideCompany()) && <Suspense fallback={null}><ChatWidget aboveBottomBar={isLearnerOnly} key={isPlatformOperator ? location.pathname.split('/').slice(0, 4).join('/') : 'company'} /></Suspense>}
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
        {isLearnerOnly && <LearnerSidebar tenant={tenant} inTrainings={inTrainings} learningSummary={learningSummary} isSigningOut={isSigningOut} onSignOut={handleSignOut} />}
        {!isLearnerOnly && <PortalSidebar tenant={tenant} session={session} capabilities={capabilities} isPlatformOperator={isPlatformOperator}
          isPlatformCompanyContext={isPlatformCompanyContext} administers={administers} mine={mine} isSigningOut={isSigningOut} onSignOut={handleSignOut} hidden={editing}>
          {sidebarNav}
        </PortalSidebar>}
        <section
          className={frame.content}
          id="app-content"
          tabIndex={-1}
        >
          <ErrorNote framed>{error}</ErrorNote>
          {/* when the SIPAT closes, and once closed: on every page of the company's panel */}
          {!isLearnerOnly && manages && <div className="mb-4 empty:hidden"><AccessStrip /></div>}
          {/* an administrator who also takes trainings keeps the admin menu, and the participant pages keep their look */}
          {/* a page that loads on demand shows this for the moment it takes; the menu around it stays */}
          <PageBoundary>
            <Suspense fallback={<LoadingState>Carregando...</LoadingState>}>
              {!isLearnerOnly && (location.pathname.startsWith('/learning') || location.pathname === '/perfil')
                ? <div className="contents" data-portal="learner"><Outlet /></div>
                : <Outlet context={isLearnerOnly ? setLearningSummary : undefined} />}
            </Suspense>
          </PageBoundary>
        </section>
      </div>
    </div>
    </UnitScopeProvider>
    </PlanProvider>
  );
}
