import { useEffect, useMemo } from 'react';
import { Navigate } from 'react-router-dom';
import RankingBadge, { useRankingStanding } from '@/ranking/RankingBadge';
import MyDrawBadge from '@/draws/mine/MyDrawBadge';
import { useMyDraws } from '@/draws/mine/useMyDraws';
import { useCoverArrival, useCoverTravel } from '@/learning/coverTravel';
import { useLearnerDoor } from '@/learning/door/useLearnerDoor';
import { getOverallProgress, type LearningSummary } from '@/learning/learningHelpers';
import { NoTrainings } from './NoTrainings';
import { TrainingList } from './TrainingList';
import { getResumePoint, groupTrainings } from '@/learning/trainings';
import { TrainingsHeader } from './TrainingsHeader';
import { TrainingsSkeleton } from './TrainingsSkeleton';
import { useLinkedTraining } from './useLinkedTraining';
import { useTrainingFilter } from './useTrainingFilter';
import { useLearningHome } from '@/learning/useLearningHome';
import LearnerButton from '@/learning/LearnerButton';
import { learningPage } from '@/learning/pageStyles';

/** "Meus treinamentos": every training of the participant in its box. A box opens the page of its training. */
export default function TrainingsPage({ participantName, participantId, setSummary }: {
  participantName?: string;
  /** Who is signed in: the home last seen is kept on the device under this person only. */
  participantId?: string;
  setSummary?: (summary: LearningSummary | null) => void;
}) {
  const { paths } = useLearnerDoor();
  const { tracks, experiences, isLoading, isFresh, failure, retry } = useLearningHome(participantId);
  const trainings = useMemo(() => groupTrainings(tracks), [tracks]);
  const travel = useCoverTravel();
  useCoverArrival(!isLoading);

  const { linkedTo, unavailable } = useLinkedTraining(trainings, isFresh);

  // with the boxes on the screen already, a failed refresh stays quiet
  const error = trainings.length === 0 && !isFresh ? failure : '';
  const ready = !isLoading && !error;
  const percentage = getOverallProgress(tracks);
  const done = trainings.filter(training => training.state === 'done').length;
  useEffect(() => {
    setSummary?.(ready && trainings.length > 0 ? { percentage, completed: done, total: trainings.length, word: 'treinamento' } : null);
  }, [setSummary, ready, percentage, done, trainings.length]);
  useEffect(() => () => setSummary?.(null), [setSummary]);

  const standing = useRankingStanding(participantId, ready && trainings.length > 0);
  const draws = useMyDraws(participantId, ready && trainings.length > 0);
  // what is on the way is one tap from the video where it stopped, without going through its page (while there is one
  // to watch: in a training that waits for its next day there is not)
  const current = trainings.find(training => training.state === 'progress' && !training.waiting);
  const resume = current ? getResumePoint(current, tracks, experiences, paths) : null;
  const { offered, filter, listed, choose } = useTrainingFilter(trainings);
  const badge = <div className="flex flex-wrap gap-3 min-[1000px]:justify-end">
    <RankingBadge gold={done > 0 && done === trainings.length} standing={standing} />
    <MyDrawBadge draws={draws} />
  </div>;

  if (linkedTo) return <Navigate replace to={paths.training(linkedTo, trainings)} />;

  return <main className={learningPage}>
    {unavailable && <p className="m-0 mb-4 rounded-xl bg-white px-4 py-3 text-[0.9375rem] font-semibold text-ink-soft" role="status">
      Este treinamento não está disponível para você. Aqui estão os seus treinamentos.
    </p>}

    <TrainingsHeader badges={badge} current={current} filter={filter} hasExtras={!!standing || !!resume || draws.length > 0} isLoading={isLoading}
      offered={offered} onChoose={choose} participantId={participantId} participantName={participantName} ready={ready} resume={resume} total={trainings.length} />

    <div className="@container mt-7 max-[640px]:mt-5">
      {isLoading && <TrainingsSkeleton />}

      {error && <div className="grid justify-items-center gap-4 rounded-[1.5rem] bg-white px-6 py-12 text-center shadow-[0_22px_44px_-26px_--alpha(var(--color-forest-deep)/45%)]" role="alert">
        <p className="m-0 text-base font-semibold text-forest">{error}</p>
        <LearnerButton onClick={retry} variant="primary">Tentar novamente</LearnerButton>
      </div>}

      {ready && trainings.length === 0 && <NoTrainings />}

      {ready && trainings.length > 0 && <TrainingList draws={draws} experiences={experiences} key={filter ?? 'all'} listed={listed} onOpen={travel}
        tracks={tracks} trainings={trainings} />}
    </div>
  </main>;
}
