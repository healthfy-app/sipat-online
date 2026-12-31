import { useEffect, useMemo } from 'react';
import type { LearningExperience, LearningTrackCard } from '@/api';
import { useLearnerDoor } from '../door/useLearnerDoor';
import type { LearningSummary } from '../learningHelpers';
import { groupTrainings } from '../trainings';
import { forgetLearningHome } from '../useLearningHome';
import { forgetRankingStanding } from '@/ranking/RankingBadge';

/**
 * The training this day belongs to: what the side bar counts, and where the way back leads. The day's own numbers move
 * here while it is watched, so they are put over the ones of the list.
 */
export function useDayTraining(
  assignedTracks: LearningTrackCard[],
  experience: LearningExperience | null,
  setSummary: ((summary: LearningSummary | null) => void) | undefined,
) {
  const { paths } = useLearnerDoor();
  const journeyTracks = useMemo(
    () => experience
      ? assignedTracks.map((track) => track.id === experience.track.id
        ? {
            ...track,
            completedLessonCount: experience.track.completedLessonCount,
            progressPercentage: experience.track.progressPercentage,
          }
        : track)
      : assignedTracks,
    [assignedTracks, experience],
  );
  const trainings = useMemo(() => groupTrainings(journeyTracks), [journeyTracks]);
  const trainingId = experience?.track.sipatEventId;
  const training = useMemo(() => trainings.find(item => item.id === trainingId), [trainings, trainingId]);

  useEffect(() => {
    if (!setSummary) {
      return;
    }
    setSummary(training
      ? { percentage: training.percentage, completed: training.partsDone, total: training.parts, word: training.word }
      : null);
  }, [setSummary, training]);

  // leaving the day: the progress moved here, so the pages of the trainings ask for the home (and the ranking) again
  useEffect(() => () => { setSummary?.(null); forgetLearningHome(); forgetRankingStanding(); }, [setSummary]);

  return training ? paths.training(training, trainings) : paths.list;
}
