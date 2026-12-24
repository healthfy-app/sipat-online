import { Suspense } from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { getSession, getTenantBranding, signIn, signOut, type IdentitySession, type TenantBranding } from './api';
import { clearCompanyAdministration, getLandingPage, managesCompany } from './app/companyAccess';
import { LeaveCompanyPanel } from './app/LeaveCompanyPanel';
import { PortalLoading } from './app/PortalLoading';
import { bringPortal, PortalDoor, portalOf } from './app/portals';
import { ClosedCompanyScreen } from './app/publicLazyPages';
import { publicPages } from './app/publicPages';
import { UnavailablePortal } from './app/UnavailablePortal';
import { usePortalBoot } from './app/usePortalBoot';
import { useSessionRefresh } from './app/useSessionRefresh';
import { useStorageWatch } from './app/useStorageWatch';
import { useStrandedCompany } from './app/useStrandedCompany';
import { useTenantLook } from './app/useTenantLook';
import { BrandThemeContext, BuddyBrandContext } from './branding';
import { partnerPages } from './partners/partnerPages';
import ScrollToTopOnNavigate from './shell/ScrollToTopOnNavigate';
import TenantIdentity from './shell/TenantIdentity';
import { stagePages } from './stagePages';
import UploadTrayDoor from './videoUploads/UploadTrayDoor';

export default function App() {
  const [state, setState] = usePortalBoot();
  const { refreshSession, justRead } = useSessionRefresh(setState);
  useStorageWatch(state.status === 'ready' ? state.session?.videoStorageOrigin ?? null : null);
  useStrandedCompany(state, setState);
  const { theme, characterBrand } = useTenantLook(state.status === 'ready' ? state.tenant : null);

  if (state.status === 'loading') {
    return <main><PortalLoading /></main>;
  }

  if (state.status === 'closed') {
    const leave = () => { void signOut().catch(() => undefined).finally(() => window.location.assign('/login')); };
    return <Suspense fallback={<main><PortalLoading /></main>}>
      <ClosedCompanyScreen accessUntil={state.accessUntil} company={state.company ?? state.tenant?.tenantName ?? ''}
        identity={state.tenant ? <TenantIdentity tenant={state.tenant} compact={false} logoAlone /> : undefined} onSignOut={leave} />
    </Suspense>;
  }

  if (state.status === 'error') return <UnavailablePortal message={state.message} />;

  const isPlatformPortal = state.platformPortal;

  async function handleSignIn(
    loginIdentifier: string,
    password: string,
  ): Promise<IdentitySession> {
    await signIn(loginIdentifier, password, isPlatformPortal);
    const session = await getSession(isPlatformPortal);
    if (!session) throw new Error('A sessão não foi iniciada. Confira suas credenciais.');
    await bringPortal(session);

    justRead();
    setState((current) =>
      current.status === 'ready' ? { ...current, session } : current,
    );
    return session;
  }

  async function handleSignOut() {
    await signOut(isPlatformPortal);
    clearCompanyAdministration();
    const tenant = await getTenantBranding();
    setState((current) =>
      current.status === 'ready' ? { ...current, tenant, session: null } : current,
    );
  }

  const { session, tenant } = state;
  const showTenant = (tenant: TenantBranding) => setState(current => (current.status === 'ready' ? { ...current, tenant } : current));

  return (
    <BrandThemeContext.Provider value={theme}>
    <BuddyBrandContext.Provider value={characterBrand}>
    <main className="app-root" style={theme}>
      <a className="skip-link" href="#app-content">Ir para o conteúdo</a>
      <BrowserRouter>
        <ScrollToTopOnNavigate />
        <LeaveCompanyPanel active={isPlatformPortal && tenant.tenantKey !== 'platform'} />
        <Routes>
          <Route
            path="/"
            element={<Navigate to={session ? getLandingPage(session) : '/login'} replace />}
          />
          {publicPages({ tenant, session, isPlatformPortal, onSignIn: handleSignIn, onSignOut: handleSignOut })}
          {stagePages({ tenant, session, manages: !!session && managesCompany(session) })}
          {partnerPages({ tenant, session, onSignOut: handleSignOut, onSaved: showTenant })}
          {/* every other page is of the portal of who is signed in, which knows its own and sends the rest to the start */}
          <Route
            path="*"
            element={session
              ? <PortalDoor key={portalOf(session)} kind={portalOf(session)} tenant={tenant} session={session}
                  onRefreshSession={isPlatformPortal ? nothing : refreshSession} onSignOut={handleSignOut} onTenant={showTenant} />
              : <Navigate to="/login" replace />}
          />
        </Routes>
        <UploadTrayDoor session={session} />
      </BrowserRouter>
    </main>
    </BuddyBrandContext.Provider>
    </BrandThemeContext.Provider>
  );
}

/** The operation's session is of no company: nobody gives or takes a unit of it. */
const nothing = () => undefined;
