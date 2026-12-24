import { Suspense } from 'react';
import { Navigate, Route } from 'react-router-dom';
import type { IdentitySession, TenantBranding } from '../api';
import LoginPage from '../login/LoginPage';
import { afterSignIn } from '../stagePages';
import { appVersion } from './appVersion';
import { getLandingPage } from './companyAccess';
import { LegalPage, PasswordRecoveryPage, PatchNotesPage, SignupPage } from './publicLazyPages';

/** The pages that stand by themselves, outside the portal's menus: signing in and signing up, passwords, the legal notice, the version notes. */
export function publicPages({ tenant, session, isPlatformPortal, onSignIn, onSignOut }: {
  tenant: TenantBranding;
  session: IdentitySession | null;
  isPlatformPortal: boolean;
  onSignIn: (loginIdentifier: string, password: string) => Promise<IdentitySession>;
  onSignOut: () => Promise<void>;
}) {
  return <>
    <Route
      path="/login"
      element={
        session ? (
          <Navigate to={afterSignIn(getLandingPage(session))} replace />
        ) : (
          <LoginPage landing={getLandingPage} onSignIn={onSignIn} tenant={tenant} version={appVersion} />
        )
      }
    />
    {/* where a person of the company makes their own access, by the link the company hands out; the operation has none */}
    <Route
      path="/cadastro"
      element={isPlatformPortal ? <Navigate to="/" replace />
        : <Suspense fallback={<div className="min-h-dvh bg-forest" />}>
            <SignupPage landing={getLandingPage} onSignIn={onSignIn} onSignOut={onSignOut} session={session} tenant={tenant} />
          </Suspense>}
    />
    <Route path="/esqueci-senha" element={<Suspense fallback={<div className="min-h-dvh bg-background" />}><PasswordRecoveryPage company={tenant.tenantName} /></Suspense>} />
    <Route path="/nova-senha" element={<Suspense fallback={<div className="min-h-dvh bg-background" />}><PasswordRecoveryPage company={tenant.tenantName} /></Suspense>} />
    {/* the legal notice is open to anyone, signed in or not */}
    <Route
      path="/privacidade"
      element={<Suspense fallback={<div className="min-h-dvh bg-background" />}>
        <LegalPage back={session ? getLandingPage(session) : '/login'} tenantName={isPlatformPortal ? 'A sua empresa' : tenant.tenantName} />
      </Suspense>}
    />
    {/* the version notes: only for who is signed in, on a page of their own */}
    <Route
      path="/novidades"
      element={!session ? <Navigate to="/login?depois=novidades" replace />
        : <Suspense fallback={<div className="min-h-dvh bg-background" />}>
            <PatchNotesPage back={{ to: getLandingPage(session), label: 'Voltar' }} current={appVersion} />
          </Suspense>}
    />
  </>;
}
