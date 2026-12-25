import { useState } from 'react';
import { filters } from './TrainingFilters';
import type { Training, TrainingState } from '@/learning/trainings';

/** The boxes shown: all of them, or those in the state the person chose. */
export function useTrainingFilter(trainings: Training[]) {
  const [chosen, setChosen] = useState<TrainingState | null>(null);
  const offered = filters.map(item => ({ ...item, count: trainings.filter(training => training.state === item.state).length })).filter(item => item.count > 0);
  // what was chosen may be gone (the last one to do was finished): then all show again
  const filter = offered.length > 1 && offered.some(item => item.state === chosen) ? chosen : null;
  const listed = filter ? trainings.filter(training => training.state === filter) : trainings;
  return { offered, filter, listed, choose: setChosen };
}
