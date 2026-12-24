import type { LearningParticipantProgress } from '@/api';
import type { ParticipationTable } from '@/api/participationTable';

/** The participation as the server answers it to a screen, made of the rows a test writes. */
export function participationTable(rows: readonly LearningParticipantProgress[] = []): ParticipationTable {
  const once = (id: (row: LearningParticipantProgress) => string) => [...new Map(rows.map(row => [id(row), row])).values()];
  const people = once(row => row.participantId);
  const days = once(row => row.trackId);
  return {
    people,
    days,
    rows: {
      person: rows.map(row => people.findIndex(person => person.participantId === row.participantId)),
      day: rows.map(row => days.findIndex(day => day.trackId === row.trackId)),
      assignedAt: rows.map(row => row.assignedAt),
      completedLessonCount: rows.map(row => row.completedLessonCount),
      progressPercentage: rows.map(row => row.progressPercentage),
      isCompleted: rows.map(row => row.isCompleted),
      watchedMilliseconds: rows.map(row => row.watchedMilliseconds ?? 0),
      completedAt: rows.map(row => row.completedAt),
      lastAccessedAt: rows.map(row => row.lastAccessedAt),
    },
  };
}
