import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { getSession, getTenantBranding, signIn, signOut, type IdentitySession, type TenantBranding } from './api';
import ClosedCompanyScreen from './access/ClosedCompanyScreen';
import { clearCompanyAdministration, getLandingPage, managesCompany } from './app/companyAccess';
import { LeaveCompanyPanel } from './app/LeaveCompanyPanel';
import { portalPages } from './app/portalPages';
import { ProtectedPortal } from './app/ProtectedPortal';
import { publicPages } from './app/publicPages';
import { UnavailablePortal } from './app/UnavailablePortal';
import { usePortalBoot } from './app/usePortalBoot';
import { useSessionEnd } from './app/useSessionEnd';
import { useSessionRefresh } from './app/useSessionRefresh';
import { useStorageWatch } from './app/useStorageWatch';
import { useStrandedCompany } from './app/useStrandedCompany';
import { useTenantLook } from './app/useTenantLook';
import { BrandThemeContext, BuddyBrandContext } from './branding';
import LoadingState from './LoadingState';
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
  useSessionEnd(setState);
  const { theme, characterBrand } = useTenantLook(state.status === 'ready' ? state.tenant : null);

  if (state.status === 'loading') {
    return <main className="grid min-h-screen place-items-center p-6 text-muted-foreground"><LoadingState className="min-h-48 flex-col text-center motion-safe:animate-loading-appear">Carregando o portal...</LoadingState></main>;
  }

  if (state.status === 'closed') {
    const leave = () => { void signOut().catch(() => undefined).finally(() => window.location.assign('/login')); };
    return <ClosedCompanyScreen accessUntil={state.accessUntil} company={state.company ?? state.tenant?.tenantName ?? ''}
      identity={state.tenant ? <TenantIdentity tenant={state.tenant} logoAlone /> : undefined} onSignOut={leave} />;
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

    justRead();
    setState((current) =>
      current.status === 'ready' ? { ...current, session } : current,
    );
    return session;
  }

  async function handleSignOut() {
    await signOut(isPlatformPortal);
    clearCompanyAdministration();
    // they are out either way: a brand that cannot be read again keeps the one on screen
    const tenant = await getTenantBranding().catch(() => null);
    setState((current) =>
      current.status === 'ready' ? { ...current, tenant: tenant ?? current.tenant, session: null } : current,
    );
  }

  const { session, tenant } = state;
  const showTenant = (tenant: TenantBranding) => setState(current => (current.status === 'ready' ? { ...current, tenant } : current));

  return (
    <BrandThemeContext.Provider value={theme!}>
    <BuddyBrandContext.Provider value={characterBrand!}>
    {/* the brand's stripe: the border keeps the room, and the line drawn over it stays on top while the page scrolls */}
    <main
      className="relative min-h-screen [border-image:linear-gradient(90deg,var(--brand-strong)_78%,var(--color-gold-242)_78%)_1] [border-top:0.25rem_solid_transparent] before:fixed before:inset-x-0 before:top-0 before:z-20 before:h-1 before:origin-left before:[background:linear-gradient(90deg,var(--brand-strong)_0_78%,var(--color-gold-242)_78%)] before:content-[''] motion-safe:before:animate-grow-in"
      style={theme}
    >
      <a className="fixed top-3 left-3 z-30 rounded-[0.375rem] bg-foreground px-3.5 py-2.5 text-white [transform:translateY(-160%)] [transition:transform_160ms_var(--ease-out)] focus:[transform:translateY(0)]" href="#app-content">Ir para o conteúdo</a>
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
          <Route
            element={
              <ProtectedPortal
                tenant={tenant}
                session={session}
                onRefreshSession={isPlatformPortal ? nothing : refreshSession}
                onSignOut={handleSignOut}
              />
            }
          >
            {portalPages({ tenant, session, onTenant: showTenant })}
          </Route>
          <Route path="*" element={<Navigate to="/" replace />} />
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
