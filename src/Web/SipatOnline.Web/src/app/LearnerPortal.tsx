import { Suspense } from 'react';
import { Navigate, Outlet, Route, Routes } from 'react-router-dom';
import { PageBoundary } from '../components/ErrorBoundary';
import { ErrorNote } from '../components/ui/note';
import LearningPage from '../LearningPage';
import LoadingState from '../LoadingState';
import { learner } from '../shell/portalFrame';
import TenantIdentity from '../shell/TenantIdentity';
import { Closed } from './Closed';
import { CertificatesPage, ChatWidget, ProfilePage } from './learnerLazyPages';
import { LearnerSidebar } from './LearnerSidebar';
import { PortalLoading } from './PortalLoading';
import type { PortalProps } from './portals';
import { ClosedCompanyScreen } from './publicLazyPages';
import { useLearningSummary } from './useLearningSummary';
import { usePortalPlan } from './usePortalPlan';
import { usePortalShell } from './usePortalShell';

/** The portal of who only takes trainings: their menu around their pages, and nothing of who administrates. */
export default function LearnerPortal({ tenant, session, onRefreshSession, onSignOut }: PortalProps) {
  const [learningSummary, setLearningSummary] = useLearningSummary();
  const { closedRefusal } = usePortalPlan({ manages: false, administers: false, onRefreshSession });
  const { pathname, error, isSigningOut, handleSignOut } = usePortalShell({ onRefreshSession, onSignOut });
  // "Meus treinamentos" holds the list, the page of a training and the page of one of its days
  const inTrainings = /^\/learning(\/(treinamentos|tracks)\/.*)?$/.test(pathname);

  // the SIPAT is over, as the session says or as a refusal just said: they keep only their certificates
  if (closedRefusal || session.closedUntil) {
    return <Suspense fallback={<PortalLoading />}>
      <ClosedCompanyScreen accessUntil={closedRefusal?.accessUntil ?? session.closedUntil} certificates company={closedRefusal?.company ?? tenant.tenantName}
        identity={<TenantIdentity tenant={tenant} logoAlone />} onSignOut={() => void handleSignOut()} />
    </Suspense>;
  }

  const frame = <>
    <Suspense fallback={null}><ChatWidget aboveBottomBar /></Suspense>
    <div className={learner.layout} data-portal="learner">
      <div className={learner.body}>
        <LearnerSidebar tenant={tenant} inTrainings={inTrainings} learningSummary={learningSummary} isSigningOut={isSigningOut} onSignOut={handleSignOut} />
        <section className={learner.content} id="app-content" tabIndex={-1}>
          <ErrorNote framed>{error}</ErrorNote>
          {/* a page that loads on demand shows this for the moment it takes; the menu around it stays */}
          <PageBoundary>
            <Suspense fallback={<LoadingState>Carregando...</LoadingState>}><Outlet context={setLearningSummary} /></Suspense>
          </PageBoundary>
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
