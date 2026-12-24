import type { LearningParticipantProgress } from './people';

type OfPerson = 'participantId' | 'loginIdentifier' | 'displayName';
type OfDay = 'trackId' | 'trackTitle' | 'lessonCount' | 'sipatEventId' | 'sipatTitle' | 'sipatStartsAt' | 'sipatEndsAt' | 'sipatStatus' | 'dayPosition' | 'opensOn';

/**
 * The participation as the server sends it to a screen: each person and each day once, and the rows as columns. The
 * columns `person` and `day` say where in the lists each row's are.
 */
export interface ParticipationTable {
  people: Pick<LearningParticipantProgress, OfPerson>[];
  days: Pick<LearningParticipantProgress, OfDay>[];
  rows: { person: number[]; day: number[] } & { [Field in Exclude<keyof LearningParticipantProgress, OfPerson | OfDay>]: LearningParticipantProgress[Field][] };
}

/** The rows as every page counts them: one per person and day. The names and the titles are the same text in all of them, and not a copy in each. */
export function participationRows({ people, days, rows }: ParticipationTable): LearningParticipantProgress[] {
  return rows.person.map((place, index) => {
    const person = people[place];
    const day = days[rows.day[index]];
    return {
      participantId: person.participantId,
      loginIdentifier: person.loginIdentifier,
      displayName: person.displayName,
      trackId: day.trackId,
      trackTitle: day.trackTitle,
      assignedAt: rows.assignedAt[index],
      lessonCount: day.lessonCount,
      completedLessonCount: rows.completedLessonCount[index],
      progressPercentage: rows.progressPercentage[index],
      isCompleted: rows.isCompleted[index],
      watchedMilliseconds: rows.watchedMilliseconds[index],
      completedAt: rows.completedAt[index],
      lastAccessedAt: rows.lastAccessedAt[index],
      sipatEventId: day.sipatEventId,
      sipatTitle: day.sipatTitle,
      sipatStartsAt: day.sipatStartsAt,
      sipatEndsAt: day.sipatEndsAt,
      sipatStatus: day.sipatStatus,
      dayPosition: day.dayPosition,
      opensOn: day.opensOn,
    };
  });
}
