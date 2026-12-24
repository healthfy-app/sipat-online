import { Suspense } from 'react';
import { Outlet } from 'react-router-dom';
import AccessStrip from '../access/AccessStrip';
import { PageBoundary } from '../components/ErrorBoundary';
import { ErrorNote } from '../components/ui/note';
import LoadingState from '../LoadingState';
import type { useLearningSummary } from './useLearningSummary';

type Props = {
  isLearnerOnly: boolean;
  manages: boolean;
  pathname: string;
  className: string;
  /** What did not work in the frame around the page. */
  error: string;
  setLearningSummary: ReturnType<typeof useLearningSummary>[1];
};

/** The part of the portal where the page of the address shows. */
export function PortalPage({ isLearnerOnly, manages, pathname, className, error, setLearningSummary }: Props) {
  return (
    <section
      className={className}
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
          {!isLearnerOnly && (pathname.startsWith('/learning') || pathname === '/perfil')
            ? <div className="contents" data-portal="learner"><Outlet /></div>
            : <Outlet context={isLearnerOnly ? setLearningSummary : undefined} />}
        </Suspense>
      </PageBoundary>
    </section>
  );
}
