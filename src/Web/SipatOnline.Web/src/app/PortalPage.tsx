import { Suspense } from 'react';
import { Outlet } from 'react-router-dom';
import AccessStrip from '../access/AccessStrip';
import { PageBoundary } from '../components/ErrorBoundary';
import { ErrorNote } from '../components/ui/note';
import LoadingState from '@/components/LoadingState';
import { management } from '../shell/portalFrame';

type Props = {
  manages: boolean;
  pathname: string;
  /** What did not work in the frame around the page. */
  error: string;
};

/** The part of the management's portal where the page of the address shows. */
export function PortalPage({ manages, pathname, error }: Props) {
  return (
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
  );
}
