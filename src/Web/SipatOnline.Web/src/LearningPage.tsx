import { lazy, Suspense, useEffect } from 'react';
import { useOutletContext, useParams, useSearchParams } from 'react-router-dom';
import LoadingState from './LoadingState';
import { reloadForNewVersion } from './lib/newVersion';
import { whenIdle } from './lib/whenIdle';
import TrainingsPage from './learning/TrainingsPage';
import type { LearningSummary } from './learning/learningHelpers';
import { loadingPanel } from './learning/pageStyles';

export type { LearningSummary } from './learning/learningHelpers';

// the list of trainings is what everyone opens first; the page of a training and the one of a day (with the player,
// the comments and the games) come when they are opened, and are fetched ahead while the phone has nothing to do
const loadTrainingPage = () => import('./learning/TrainingPage');
const loadTrackPage = () => import('./learning/LearningTrackPage');
const TrainingPage = lazy(() => loadTrainingPage().catch(reloadForNewVersion));
const LearningTrackPage = lazy(() => loadTrackPage().catch(reloadForNewVersion));

/** The participant's area: every training in its box, the page of one training, and the page of one of its days. */
export default function LearningPage({
  participantName,
  participantId,
}: {
  participantName?: string;
  participantId?: string;
}) {
  const { trackId, trainingId } = useParams();
  const [searchParams] = useSearchParams();
  const setSummary = useOutletContext<((summary: LearningSummary | null) => void) | undefined>();
  useEffect(() => whenIdle(() => { void loadTrainingPage().then(loadTrackPage).catch(() => undefined); }), []);
  if (trackId) {
    return <Suspense fallback={<LoadingState className={loadingPanel}>Carregando o dia...</LoadingState>}>
      <LearningTrackPage participantId={participantId} resumeLessonId={searchParams.get('lesson')} setSummary={setSummary} trackId={trackId} />
    </Suspense>;
  }
  return <Suspense fallback={<LoadingState>Carregando...</LoadingState>}>
    {trainingId
      ? <TrainingPage key={trainingId} participantId={participantId} setSummary={setSummary} trainingId={trainingId} />
      : <TrainingsPage participantId={participantId} participantName={participantName} setSummary={setSummary} />}
  </Suspense>;
}
