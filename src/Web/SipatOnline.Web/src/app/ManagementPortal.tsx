import { Suspense } from 'react';
import { Navigate, Outlet, Route, Routes } from 'react-router-dom';
import { configureCompanyAdministration, getCompanyAdministrationId, isInsideCompany, setUploadScope } from '../api';
import AccessStrip from '../access/AccessStrip';
import { isCompanyPanelMode } from '../companies/companyContextMode';
import { PageBoundary } from '../components/ErrorBoundary';
import { ErrorNote } from '../components/ui/note';
import LoadingState from '../LoadingState';
import { PartnerCompanyBanner, partnerActing } from '../partners/partnerPages';
import { PlanProvider } from '../plans/PlanContext';
import { CompanyStrip, companyStripButton } from '../shell/CompanyStrip';
import { management } from '../shell/portalFrame';
import TenantIdentity from '../shell/TenantIdentity';
import { UnitScopeProvider } from '../trainings/unitScope';
import { administersCompany, companyContextKey, managesCompany } from './companyAccess';
import { ChatWidget } from './learnerLazyPages';
import { portalPages } from './portalPages';
import { PortalLoading } from './PortalLoading';
import type { PortalProps } from './portals';
import { PortalSidebar } from './PortalSidebar';
import { ClosedCompanyScreen } from './publicLazyPages';
import { SidebarNav } from './SidebarNav';
import { usePortalPlan } from './usePortalPlan';
import { usePortalShell } from './usePortalShell';
import { cn } from '@/lib/utils';

/** The portal of who administrates a company, or some units of it, and of the operation: the menu of who the person is around the page of the address. */
export default function ManagementPortal({ tenant, session, onRefreshSession, onSignOut, onTenant }: PortalProps) {
  // what the company can do and its plan: the menu shows everything, with a lock on what a plan above has, and the
  // medal by the logo shows the plan
  const manages = managesCompany(session);
  const administers = administersCompany(session);
  const { capabilities, planSettled, closedRefusal } = usePortalPlan({ manages, administers, onRefreshSession });
  const { pathname, error, isSigningOut, handleSignOut } = usePortalShell({ onRefreshSession, onSignOut });
  // videos go to the operation's library or to the company's own, by who is signed in; the upload queue follows it
  // (the operation, while inside a company, sends for that company)
  setUploadScope(!session.can.operate || getCompanyAdministrationId() !== null ? 'company' : 'platform');

  // a coordinator: everything of the company's pages is of their units, and of no other
  const mine = manages && !session.can.wholeCompany;
  const isPlatformOperator = session.can.operate;
  const companyWorkspaceId = /^\/platform\/companies\/([^/]+)/.exec(pathname)?.[1] ?? null;
  // inside the company workspace the operator keeps the workspace menu, even though the company is set for the calls to its admin routes
  const isPlatformCompanyContext = isCompanyPanelMode(isPlatformOperator, pathname, getCompanyAdministrationId());
  // the pages of one company (its administrator's, or the operation's while it looks at a company): they follow the unit chosen at the top
  const companyPages = isPlatformOperator
    ? isPlatformCompanyContext ? pathname.startsWith('/admin') : companyWorkspaceId !== null
    : manages && pathname.startsWith('/admin');
  const unitScopeCompany = isPlatformOperator ? (isPlatformCompanyContext ? getCompanyAdministrationId() : companyWorkspaceId) : null;

  function handleReturnToPlatform() {
    configureCompanyAdministration(null);
    window.sessionStorage.removeItem(companyContextKey);
  }

  // the SIPAT is over, as the session says or as a refusal just said: who does not administrate keeps only their certificates
  if ((closedRefusal || session.closedUntil) && !administers && !session.can.operate) {
    return <Suspense fallback={<PortalLoading />}>
      <ClosedCompanyScreen accessUntil={closedRefusal?.accessUntil ?? session.closedUntil} certificates company={closedRefusal?.company ?? tenant.tenantName}
        identity={<TenantIdentity tenant={tenant} logoAlone />} onSignOut={() => void handleSignOut()} />
    </Suspense>;
  }

  // the same links serve the desktop sidebar and the phone menu
  const sidebarNav = <SidebarNav tenant={tenant} session={session} pathname={pathname} manages={manages} administers={administers} mine={mine}
    isPlatformOperator={isPlatformOperator} isPlatformCompanyContext={isPlatformCompanyContext} companyWorkspaceId={companyWorkspaceId}
    companyPages={companyPages} capabilities={capabilities} planSettled={planSettled} />;

  // the course editor takes the whole screen
  const editing = /^\/platform\/courses\/[^/]+\/edit$/.test(pathname);

  const frame = (
    // the operation's own pages are held by no plan, not even while they look at one company
    <PlanProvider buys={!mine} operator={isPlatformOperator} capabilities={isPlatformOperator && !isPlatformCompanyContext ? null : capabilities} companyName={tenant.tenantName} settled={planSettled || !manages}>
    <UnitScopeProvider companyId={isPlatformOperator && !isPlatformCompanyContext ? companyWorkspaceId ?? undefined : undefined} enabled={companyPages} mine={mine}
      reaches={mine ? session.coordinates.map(unit => unit.id).join() : undefined} scopeKey={unitScopeCompany ? `company:${unitScopeCompany}` : tenant.tenantKey}>
    {/* the chat: for the people of a company, and for the operation while it is inside one */}
    {(!isPlatformOperator || isInsideCompany()) && <Suspense fallback={null}><ChatWidget aboveBottomBar={false} key={isPlatformOperator ? pathname.split('/').slice(0, 4).join('/') : 'company'} /></Suspense>}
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
        <PortalSidebar tenant={tenant} session={session} capabilities={capabilities} isPlatformOperator={isPlatformOperator}
          isPlatformCompanyContext={isPlatformCompanyContext} administers={administers} mine={mine} isSigningOut={isSigningOut} onSignOut={handleSignOut} hidden={editing}>
          {sidebarNav}
        </PortalSidebar>
        <section
          className={management.content}
          id="app-content"
          tabIndex={-1}
        >
          <ErrorNote framed>{error}</ErrorNote>
          {/* when the SIPAT closes, and once closed: on every page of the company's panel */}
          {manages && <div className="mb-4 empty:hidden"><AccessStrip /></div>}
          {/* an administrator who also takes trainings keeps the admin menu, and the participant pages keep their look */}
          {/* a page that loads on demand shows this for the moment it takes; the menu around it stays */}
          <PageBoundary>
            <Suspense fallback={<LoadingState>Carregando...</LoadingState>}>
              {pathname.startsWith('/learning') || pathname === '/perfil'
                ? <div className="contents" data-portal="learner"><Outlet /></div>
                : <Outlet />}
            </Suspense>
          </PageBoundary>
        </section>
      </div>
    </div>
    </UnitScopeProvider>
    </PlanProvider>
  );

  return <Routes>
    <Route element={frame}>{portalPages({ tenant, session, onTenant })}</Route>
    <Route path="*" element={<Navigate to="/" replace />} />
  </Routes>;
}
