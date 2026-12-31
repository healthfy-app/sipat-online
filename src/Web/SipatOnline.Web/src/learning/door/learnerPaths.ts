import { createTrackSlug } from '../learningHelpers';

interface Named { id: string; title: string }

/** Where the pages of the trainings live, under one root: whoever opens them, they lead to each other the same way. */
export interface LearnerPaths {
  /** Every training, in its box. */
  list: string;
  /** The page of a training, among the ones listed. */
  training: (training: Named, trainings: readonly Named[]) => string;
  /** The page of a day, among all of them. */
  day: (day: Named, days: readonly Named[]) => string;
}

/** What an address calls one of them: its name; two with the same name (or a name without letters) go by their id. */
function addressed(one: Named, all: readonly Named[]): string {
  const slug = createTrackSlug(one.title);
  const shared = all.some(other => other.id !== one.id && createTrackSlug(other.title) === slug);
  return slug && !shared ? slug : one.id;
}

export const learnerPaths = (root: string): LearnerPaths => ({
  list: root,
  training: (training, trainings) => `${root}/treinamentos/${addressed(training, trainings)}`,
  day: (day, days) => `${root}/tracks/${addressed(day, days)}`,
});
