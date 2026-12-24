import { Suspense, useState } from 'react';
import { Navigate, Outlet, Route, Routes } from 'react-router-dom';
import LearningPage, { type LearningSummary } from '../LearningPage';
import LoadingState from '../LoadingState';
import TenantIdentity from '../shell/TenantIdentity';
import { Closed } from './Closed';
import { closedSipat } from './closedSipat';
import { CertificatesPage, ChatWidget, ProfilePage } from './learnerLazyPages';
import { LearnerSidebar } from './LearnerSidebar';
import { PortalLoading } from './PortalLoading';
import type { PortalProps } from './portals';
import { ClosedCompanyScreen } from './publicLazyPages';
import { usePortalPlan } from './usePortalPlan';
import { usePortalShell } from './usePortalShell';

/** The portal of who only takes trainings: their menu around their pages, and nothing of who administrates. */
export default function LearnerPortal({ tenant, session, onRefreshSession, onSignOut }: PortalProps) {
  const [learningSummary, setLearningSummary] = useState<LearningSummary | null>(null);
  const { closedRefusal } = usePortalPlan({ manages: false, administers: false, onRefreshSession });
  const { pathname, signOut } = usePortalShell({ onRefreshSession, onSignOut });
  // "Meus treinamentos" holds the list, the page of a training and the page of one of its days
  const inTrainings = /^\/learning(\/(treinamentos|tracks)\/.*)?$/.test(pathname);

  const closed = closedSipat(session, closedRefusal, false);
  if (closed) {
    return <Suspense fallback={<PortalLoading />}>
      <ClosedCompanyScreen accessUntil={closed.accessUntil} certificates company={closed.company ?? tenant.tenantName}
        identity={<TenantIdentity tenant={tenant} compact={false} logoAlone />} onSignOut={() => void signOut.handleSignOut()} />
    </Suspense>;
  }

  const frame = <>
    <Suspense fallback={null}><ChatWidget aboveBottomBar /></Suspense>
    <div className="portal-layout portal-layout-learner">
      <div className="portal-body portal-body-learner">
        <LearnerSidebar tenant={tenant} inTrainings={inTrainings} learningSummary={learningSummary} isSigningOut={signOut.isSigningOut} onSignOut={() => void signOut.handleSignOut()} />
        <section className="portal-content portal-content-learner" id="app-content" tabIndex={-1}>
          {signOut.error && <p className="form-error" role="alert">{signOut.error}</p>}
          {/* a page that loads on demand shows this for the moment it takes; the menu around it stays */}
          <Suspense fallback={<LoadingState>Carregando...</LoadingState>}><Outlet context={setLearningSummary} /></Suspense>
        </section>
      </div>
    </div>
  </>;
  const trainings = <LearningPage participantId={session.id} participantName={session.displayName} />;

  return <Routes>
    <Route element={frame}>
      <Route path="/learning" element={trainings} />
      {/* the page of one training, by its name (or its id) */}
      <Route path="/learning/treinamentos/:trainingId" element={trainings} />
      <Route path="/learning/tracks/:trackId" element={trainings} />
      <Route path="/learning/certificates" element={<CertificatesPage />} />
      <Route path="/perfil" element={<ProfilePage brandColor={tenant.primaryColor} live3d={tenant.avatar3d === true} />} />
      {/* the pages of who administrates the company and of the operation say whose they are */}
      <Route path="/admin/*" element={<Closed session={session} />} />
      <Route path="/platform/*" element={<Closed session={session} />} />
    </Route>
    <Route path="*" element={<Navigate to="/" replace />} />
  </Routes>;
}
