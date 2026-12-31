import { Route } from 'react-router-dom';
import type { IdentitySession } from '../api';
import { observerRoot } from '@/observer/observerPaths';
import { Closed } from './Closed';
import { observesCompany } from './companyAccess';
import { LearningPage, ObserverPage } from './lazyPages';

/**
 * The pages of the trainings inside the management's portal: the ones of who administrates and also takes them, and the ones
 * of the company the operation is in, which it sees as the people of that company do.
 */
export function trainingPages(session: IdentitySession) {
  const own = session.can.learn ? <LearningPage participantId={session.id} participantName={session.displayName} /> : <Closed session={session} />;
  return <>
    <Route path="/learning" element={own} />
    {/* the page of one training, by its name (or its id) */}
    <Route path="/learning/treinamentos/:trainingId" element={own} />
    <Route path="/learning/tracks/:trackId" element={own} />
    {/* the same pages, of nobody in particular */}
    <Route path={observerRoot} element={observesCompany(session) ? <ObserverPage /> : <Closed session={session} />}>
      <Route index element={<LearningPage />} />
      <Route path="treinamentos/:trainingId" element={<LearningPage />} />
      <Route path="tracks/:trackId" element={<LearningPage />} />
    </Route>
  </>;
}
