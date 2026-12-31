import type { LearningParticipantProgress } from '../api';
import { activeInLastDays, activeParticipantsByDay, type DatePeople } from './activity';
import { completionsByDate, peopleWithCompletions } from './companyDashboardData';

/** The training over time: who finished a day of it and who came in, on each date and in all of them. */
export interface Pace {
  completions: readonly DatePeople[];
  /** Who finished some day, each once. */
  finished: ReadonlySet<string>;
  visits: readonly DatePeople[];
  /** Who came in during the last seven days. */
  lately: ReadonlySet<string>;
}

export const paceOf = (participation: readonly LearningParticipantProgress[]): Pace => ({
  completions: completionsByDate(participation), finished: peopleWithCompletions(participation),
  visits: activeParticipantsByDay(participation), lately: activeInLastDays(participation, 7),
});
