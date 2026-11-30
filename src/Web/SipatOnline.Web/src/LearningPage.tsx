import { useOutletContext, useParams, useSearchParams } from 'react-router-dom';
import './LearningCatalog.css';
import LearningTrackPage from './learning/LearningTrackPage';
import TrainingPage from './learning/TrainingPage';
import TrainingsPage from './learning/TrainingsPage';
import type { LearningSummary } from './learning/learningHelpers';

export type { LearningSummary } from './learning/learningHelpers';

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
  if (trackId) {
    return <LearningTrackPage resumeLessonId={searchParams.get('lesson')} setSummary={setSummary} trackId={trackId} />;
  }
  return trainingId
    ? <TrainingPage key={trainingId} participantId={participantId} setSummary={setSummary} trainingId={trainingId} />
    : <TrainingsPage participantId={participantId} participantName={participantName} setSummary={setSummary} />;
}
