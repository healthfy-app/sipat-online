import { lazy, Suspense, useEffect } from 'react';
import { useOutletContext, useParams, useSearchParams } from 'react-router-dom';
import './LearningCatalog.css';
// the look of the page of a training and of a day stays with the first page, in the order it always had: only their
// code waits until they are opened (a sheet loaded later would win over the ones before it and change the look)
import './PlatformCourses.css';
import './games/games.css';
import '@sipat/video-player/style.css';
import './learning/WeekVideos.css';
import './learning/UpNextCard.css';
import './learning/DayPage.css';
import './learning/LearningMotion.css';
import LoadingState from './LoadingState';
import { reloadForNewVersion } from './lib/newVersion';
import TrainingsPage from './learning/TrainingsPage';
import type { LearningSummary } from './learning/learningHelpers';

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
  tenantName?: string;
}) {
  const { trackId, trainingId } = useParams();
  const [searchParams] = useSearchParams();
  const setSummary = useOutletContext<((summary: LearningSummary | null) => void) | undefined>();
  useEffect(() => whenIdle(() => { void loadTrainingPage().then(loadTrackPage).catch(() => undefined); }), []);
  if (trackId) {
    return <Suspense fallback={<LoadingState className="learning-state">Carregando o dia...</LoadingState>}>
      <LearningTrackPage participantId={participantId} resumeLessonId={searchParams.get('lesson')} setSummary={setSummary} trackId={trackId} />
    </Suspense>;
  }
  return <Suspense fallback={<LoadingState>Carregando...</LoadingState>}>
    {trainingId
      ? <TrainingPage key={trainingId} participantId={participantId} setSummary={setSummary} trainingId={trainingId} />
      : <TrainingsPage participantId={participantId} participantName={participantName} setSummary={setSummary} />}
  </Suspense>;
}

/** Runs `work` once the page is drawn and the phone is idle (a few seconds at most); the returned function cancels it. */
function whenIdle(work: () => void): () => void {
  if (typeof window.requestIdleCallback === 'function') {
    const id = window.requestIdleCallback(work, { timeout: 4000 });
    return () => window.cancelIdleCallback(id);
  }
  const id = window.setTimeout(work, 2000);
  return () => window.clearTimeout(id);
}
