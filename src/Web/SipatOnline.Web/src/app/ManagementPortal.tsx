import { Menu } from 'lucide-react';
import { Suspense, useEffect, useState } from 'react';
import { Link, Navigate, Outlet, Route, Routes } from 'react-router-dom';
import { configureCompanyAdministration, getCompanyAdministrationId, isInsideCompany, setUploadScope } from '../api';
import AccessStrip from '../access/AccessStrip';
import PlanMedal from '../companies/PlanMedal';
import { Button } from '../components/ui/button';
import { Sheet } from '../components/ui/sheet';
import LanguageSwitch from '../i18n/LanguageSwitch';
import LoadingState from '../LoadingState';
import { PartnerCompanyBanner, partnerActing } from '../partners/partnerPages';
import { PlanProvider } from '../plans/PlanContext';
import { SidebarAccount } from '../shell/SidebarAccount';
import TenantIdentity from '../shell/TenantIdentity';
import { UnitMenu, UnitScopeProvider } from '../trainings/unitScope';
import { appVersion } from './appVersion';
import { closedSipat } from './closedSipat';
import { administersCompany, companyContextKey, getLandingPage, managesCompany } from './companyAccess';
import { CompanyAdminNav, CompanyNav, OperationNav } from './lazyPages';
import { ChatWidget } from './learnerLazyPages';
import { PortalLoading } from './PortalLoading';
import { portalPages } from './portalPages';
import { portalPlace } from './portalPlace';
import type { PortalProps } from './portals';
import { ClosedCompanyScreen } from './publicLazyPages';
import { usePortalPlan } from './usePortalPlan';
import { usePortalShell } from './usePortalShell';

/** The portal of who administrates a company, or some units of it, and of the operation: the menu of who the person is around the page of the address. */
export default function ManagementPortal({ tenant, session, onRefreshSession, onSignOut, onTenant }: PortalProps) {
  // what the company can do and its plan: the menu shows everything, with a lock on what a plan above has, and the
  // medal by the logo shows the plan
  const manages = managesCompany(session);
  const administers = administersCompany(session);
  const { capabilities, planSettled, closedRefusal } = usePortalPlan({ manages, administers, onRefreshSession });
  const { pathname, signOut } = usePortalShell({ onRefreshSession, onSignOut });
  const { isSigningOut } = signOut;
  const handleSignOut = () => void signOut.handleSignOut();
  // videos go to the operation's library or to the company's own, by who is signed in; the upload queue follows it
  // (the operation, while inside a company, sends for that company)
  setUploadScope(!session.can.operate || getCompanyAdministrationId() !== null ? 'company' : 'platform');
  // the phone menu (sheet) closes whenever the page changes, including after tapping one of its links
  const [isMenuOpen, setIsMenuOpen] = useState(false);
  useEffect(() => { setIsMenuOpen(false); }, [pathname]);

  const { mine, isPlatformOperator, companyWorkspaceId, isPlatformCompanyContext, companyPages, unitScopeCompany, editing } = portalPlace(session, pathname, manages);

  function handleReturnToPlatform() {
    configureCompanyAdministration(null);
    window.sessionStorage.removeItem(companyContextKey);
  }

  const closed = closedSipat(session, closedRefusal, administers);
  if (closed) {
    return <Suspense fallback={<PortalLoading />}>
      <ClosedCompanyScreen accessUntil={closed.accessUntil} certificates company={closed.company ?? tenant.tenantName}
        identity={<TenantIdentity tenant={tenant} compact={false} logoAlone />} onSignOut={handleSignOut} />
    </Suspense>;
  }

  // the same links serve the desktop sidebar and the phone menu
  const sidebarNav = (
    <Suspense fallback={null}>
      {/* the unit the company is looked at through: it sits above the menu it filters, in the side bar and in the phone's menu */}
      {/* inside a company the operation's menu shows the unit in the company's own card (see CompanyNav) */}
      {companyPages && !(isPlatformOperator && !isPlatformCompanyContext && companyWorkspaceId) && <UnitMenu manageHref={manages && pathname.startsWith('/admin') ? '/admin/cadastro' : undefined} />}
      {manages && (!isPlatformOperator || isPlatformCompanyContext) && <CompanyAdminNav administers={administers} capabilities={capabilities}
        learns={session.can.learn && !isPlatformCompanyContext} operation={isPlatformOperator} planSettled={planSettled} tenant={tenant}
        scope={!mine ? 'GESTÃO DA EMPRESA' : session.coordinates.length > 1 ? 'GESTÃO DAS UNIDADES' : 'GESTÃO DA UNIDADE'} />}
      {isPlatformOperator && !isPlatformCompanyContext && companyWorkspaceId && <CompanyNav companyId={companyWorkspaceId} />}
      {isPlatformOperator && !isPlatformCompanyContext && !companyWorkspaceId && <OperationNav />}
    </Suspense>
  );

  const frame = (
    // the operation's own pages are held by no plan, not even while they look at one company
    <PlanProvider buys={!mine} operator={isPlatformOperator} capabilities={isPlatformOperator && !isPlatformCompanyContext ? null : capabilities} companyName={tenant.tenantName} settled={planSettled || !manages}>
    <UnitScopeProvider companyId={isPlatformOperator && !isPlatformCompanyContext ? companyWorkspaceId ?? undefined : undefined} enabled={companyPages} mine={mine}
      reaches={mine ? session.coordinates.map(unit => unit.id).join() : undefined} scopeKey={unitScopeCompany ? `company:${unitScopeCompany}` : tenant.tenantKey}>
    {/* the chat: for the people of a company, and for the operation while it is inside one */}
    {(!isPlatformOperator || isInsideCompany()) && <Suspense fallback={null}><ChatWidget aboveBottomBar={false} key={isPlatformOperator ? pathname.split('/').slice(0, 4).join('/') : 'company'} /></Suspense>}
    <div className={`portal-layout${isPlatformOperator ? ' portal-layout-platform' : ''}${isPlatformCompanyContext || partnerActing() ? ' portal-layout-company-context' : ''}${editing ? ' portal-layout-course-editor' : ''}`}>
      {isPlatformCompanyContext && (
        <aside aria-label="Modo de administração da empresa" className="company-context-banner" role="status">
          <span>
            <strong>Modo operador · Administrando {tenant.tenantName}</strong>
            <span> · Você está agindo em nome desta empresa.</span>
          </span>
          <a className="button button-secondary company-context-return" href="/platform" onClick={handleReturnToPlatform}>
            Voltar à plataforma
          </a>
        </aside>
      )}
      {partnerActing() && <PartnerCompanyBanner company={tenant.tenantName} />}
      <div className="portal-body">
        <aside aria-label="Navegação principal" className="sidebar">
          <div className="sidebar-brand">
            <Link
              aria-label={`${tenant.tenantName} - início`}
              className="brand-link sidebar-brand-link"
              // inside a company's panel the logo is that company's: it leads to its overview, not out of it
              to={isPlatformCompanyContext ? '/admin/dashboard' : getLandingPage(session)}
            >
              <TenantIdentity tenant={tenant} compact wideFrom={1.6} />
            </Link>
            {capabilities?.plan && (!isPlatformOperator || isPlatformCompanyContext) && <PlanMedal plan={capabilities.plan} />}
          </div>
          {/* on the phone the bar keeps only the logo and this button; the links and "Sair" open in a side panel */}
          <div className="contents max-[861px]:hidden">{sidebarNav}</div>
          <button
            aria-expanded={isMenuOpen}
            aria-label="Abrir menu"
            className="ml-auto hidden size-11 shrink-0 cursor-pointer place-items-center rounded-[0.625rem] border-0 bg-transparent p-0 text-[#12332c] transition-colors active:bg-[#eef3f1] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary max-[861px]:inline-grid"
            onClick={() => setIsMenuOpen(true)}
            type="button"
          >
            <Menu aria-hidden="true" className="size-[1.375rem]" />
          </button>
          {/* who is in and where, with the way out beside it; then the language; then the small print */}
          <div className="sidebar-account max-[861px]:hidden!">
            <SidebarAccount name={session.displayName} onSignOut={handleSignOut} profile={!isPlatformOperator} signingOut={isSigningOut}
              role={isPlatformOperator ? isPlatformCompanyContext ? 'Operação, nesta empresa' : 'Operação SIPAT Online' : administers ? 'Administrador' : mine ? 'Coordenador' : 'Portal da empresa'} />
          </div>
          <div className="sidebar-footer flex-wrap gap-y-2 [&>*]:whitespace-nowrap">
            <LanguageSwitch className="basis-full" />
            <Link className="rounded-sm text-inherit underline-offset-4 transition-colors hover:text-primary hover:underline" to="/privacidade">Aviso legal</Link>
            <Link className="ml-auto rounded-sm text-inherit underline-offset-4 transition-colors hover:text-primary hover:underline" title="Ver o que mudou em cada versão" to="/novidades">{appVersion ? `v${appVersion}` : 'Novidades'}</Link>
          </div>
        </aside>
        {isMenuOpen && (
          <Sheet className="w-[min(20rem,86vw)]" onClose={() => setIsMenuOpen(false)} title="Menu">
            <nav
              aria-label="Menu"
              className={[
                'flex min-h-full flex-col gap-0.5',
                '[&_.sidebar-label]:block! [&_.sidebar-label]:mx-2 [&_.sidebar-label]:mt-3 [&_.sidebar-label]:mb-1 [&_.sidebar-label]:text-[11px] [&_.sidebar-label]:font-semibold [&_.sidebar-label]:tracking-[0.08em] [&_.sidebar-label]:text-muted-foreground [&_.sidebar-label:first-child]:mt-0',
                '[&_.sidebar-link]:flex [&_.sidebar-link]:min-h-11 [&_.sidebar-link]:items-center [&_.sidebar-link]:rounded-lg [&_.sidebar-link]:bg-transparent [&_.sidebar-link]:px-3 [&_.sidebar-link]:text-[15px] [&_.sidebar-link]:font-medium [&_.sidebar-link]:text-muted-foreground [&_.sidebar-link]:shadow-none',
                '[&_.sidebar-link.active]:bg-accent [&_.sidebar-link.active]:font-semibold [&_.sidebar-link.active]:text-primary',
              ].join(' ')}
            >
              {sidebarNav}
              <div className="mt-auto grid gap-2.5 border-t border-border pt-4 text-sm font-bold text-foreground">
                <span>{session.displayName}</span>
                {!isPlatformOperator && <Button asChild variant="outline"><Link to="/perfil">Meu perfil</Link></Button>}
                <Button disabled={isSigningOut} onClick={handleSignOut} type="button" variant="outline">
                  {isSigningOut ? 'Saindo...' : 'Sair'}
                </Button>
              </div>
            </nav>
          </Sheet>
        )}
        <section className="portal-content" id="app-content" tabIndex={-1}>
          {signOut.error && <p className="form-error" role="alert">{signOut.error}</p>}
          {/* when the SIPAT closes, and once closed: on every page of the company's panel */}
          {manages && <div className="mb-4 empty:hidden"><AccessStrip /></div>}
          {/* an administrator who also takes trainings keeps the admin menu, and the participant pages keep their look */}
          {/* a page that loads on demand shows this for the moment it takes; the menu around it stays */}
          <Suspense fallback={<LoadingState>Carregando...</LoadingState>}>
            {pathname.startsWith('/learning') || pathname === '/perfil'
              ? <div className="portal-layout-learner contents"><Outlet /></div>
              : <Outlet />}
          </Suspense>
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
