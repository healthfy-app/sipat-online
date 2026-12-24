import type { LearningParticipantProgress, ParticipantAccount } from './api';
import { plain } from './lib/search';

/** Whether someone has begun a training. */
export const hasStarted = (row: { completedLessonCount: number; progressPercentage: number }): boolean => row.completedLessonCount > 0 || row.progressPercentage > 0;

export type ParticipantProgressStatus =
  | 'completed'
  | 'in-progress'
  | 'not-started'
  | 'no-tracks'
  | 'inactive';

export type ParticipantProgressFilter = 'all' | ParticipantProgressStatus;

export const participantProgressStatuses: readonly ParticipantProgressStatus[] = [
  'completed',
  'in-progress',
  'not-started',
  'no-tracks',
  'inactive',
];

export interface ParticipantProgressSummary {
  participant: ParticipantAccount;
  tracks: LearningParticipantProgress[];
  assignedTrackCount: number;
  completedTrackCount: number;
  lessonCount: number;
  completedLessonCount: number;
  overallProgressPercentage: number;
  status: ParticipantProgressStatus;
}

export interface CompanyLearningOverview {
  participantCount: number;
  activeParticipantCount: number;
  assignedTrackCount: number;
  completedTrackCount: number;
  lessonCount: number;
  completedLessonCount: number;
  overallProgressPercentage: number;
  participantDistribution: { status: ParticipantProgressStatus; count: number }[];
  trackProgress: {
    trackId: string;
    trackTitle: string;
    trainingId?: string;
    trainingTitle?: string;
    dayPosition?: number;
    participantCount: number;
    completedParticipantCount: number;
    averageProgressPercentage: number;
  }[];
}

// one for every call: the same order as localeCompare(…, 'pt-BR'), without asking for the locale at each comparison
const inPortuguese = new Intl.Collator('pt-BR');

export function summarizeParticipants(
  participants: readonly ParticipantAccount[],
  participation: readonly LearningParticipantProgress[],
): ParticipantProgressSummary[] {
  const tracksByParticipant = new Map<string, LearningParticipantProgress[]>();
  for (const track of participation) {
    const assigned = tracksByParticipant.get(track.participantId) ?? [];
    assigned.push(track);
    tracksByParticipant.set(track.participantId, assigned);
  }

  return participants.map((participant) => {
    const tracks = tracksByParticipant.get(participant.id) ?? [];
    const lessonCount = tracks.reduce((total, track) => total + count(track.lessonCount), 0);
    const completedLessonCount = tracks.reduce(
      (total, track) => total + Math.min(count(track.lessonCount), count(track.completedLessonCount)),
      0,
    );
    const completedTrackCount = tracks.filter((track) => track.isCompleted).length;
    const hasProgress = tracks.some(
      hasStarted,
    );
    const status: ParticipantProgressStatus = !participant.isActive
      ? 'inactive'
      : tracks.length === 0
        ? 'no-tracks'
        : completedTrackCount === tracks.length
          ? 'completed'
          : hasProgress
            ? 'in-progress'
            : 'not-started';

    return {
      participant,
      tracks: [...tracks].sort((left, right) => inPortuguese.compare(left.trackTitle, right.trackTitle)),
      assignedTrackCount: tracks.length,
      completedTrackCount,
      lessonCount,
      completedLessonCount,
      overallProgressPercentage: lessonCount === 0 ? 0 : Math.round(completedLessonCount * 100 / lessonCount),
      status,
    };
  }).sort((left, right) => inPortuguese.compare(left.participant.displayName, right.participant.displayName));
}

/**
 * Whose numbers a training's are: the people with access that have at least one of its days, with their rows. Who does not
 * receive it, who lost the access and who is not in the list count in nothing. `outside` are the ones with access that do
 * not receive it.
 */
export function receiving(
  participants: readonly ParticipantAccount[],
  participation: readonly LearningParticipantProgress[],
): { people: ParticipantAccount[]; rows: LearningParticipantProgress[]; outside: ParticipantAccount[] } {
  const withDays = new Set(participation.map((row) => row.participantId));
  const active = participants.filter((person) => person.isActive);
  const people = active.filter((person) => withDays.has(person.id));
  const counted = new Set(people.map((person) => person.id));
  return {
    people,
    rows: participation.filter((row) => counted.has(row.participantId)),
    outside: active.filter((person) => !withDays.has(person.id)),
  };
}

export function filterParticipantProgress(
  participants: readonly ParticipantProgressSummary[],
  query: string,
  status: ParticipantProgressFilter,
): ParticipantProgressSummary[] {
  const normalizedQuery = plain(query.trim());
  return participants.filter((summary) => {
    const matchesStatus = status === 'all' || summary.status === status;
    if (!matchesStatus) return false;
    if (!normalizedQuery) return true;
    return plain(summary.participant.displayName.trim()).includes(normalizedQuery)
      || plain(summary.participant.loginIdentifier.trim()).includes(normalizedQuery);
  });
}

/** `summaries`: what `summarizeParticipants` said of the same people and rows, for a caller that already has it. */
export function summarizeCompanyProgress(
  participants: readonly ParticipantAccount[],
  participation: readonly LearningParticipantProgress[],
  summaries: readonly ParticipantProgressSummary[] = summarizeParticipants(participants, participation),
): CompanyLearningOverview {
  const distribution = participantProgressStatuses.map((status) => ({
    status,
    count: summaries.filter((summary) => summary.status === status).length,
  }));
  const assignedTracks = summaries.flatMap((summary) => summary.tracks);
  const lessonCount = summaries.reduce((total, summary) => total + summary.lessonCount, 0);
  const completedLessonCount = summaries.reduce((total, summary) => total + summary.completedLessonCount, 0);
  const tracksById = new Map<string, LearningParticipantProgress[]>();

  for (const track of assignedTracks) {
    const assigned = tracksById.get(track.trackId) ?? [];
    assigned.push(track);
    tracksById.set(track.trackId, assigned);
  }

  return {
    participantCount: summaries.length,
    activeParticipantCount: summaries.filter((summary) => summary.participant.isActive).length,
    assignedTrackCount: assignedTracks.length,
    completedTrackCount: assignedTracks.filter((track) => track.isCompleted).length,
    lessonCount,
    completedLessonCount,
    overallProgressPercentage: lessonCount === 0 ? 0 : Math.round(completedLessonCount * 100 / lessonCount),
    participantDistribution: distribution,
    trackProgress: [...tracksById.entries()]
      .map(([trackId, tracks]) => ({
        trackId,
        trackTitle: tracks[0].trackTitle,
        trainingId: tracks[0].sipatEventId ?? undefined,
        trainingTitle: tracks[0].sipatTitle ?? undefined,
        dayPosition: tracks[0].dayPosition ?? undefined,
        participantCount: tracks.length,
        completedParticipantCount: tracks.filter((track) => track.isCompleted).length,
        averageProgressPercentage: Math.round(
          tracks.reduce((total, track) => total + Math.min(100, Math.max(0, track.progressPercentage)), 0)
            / tracks.length,
        ),
      }))
      .sort((left, right) => inPortuguese.compare(left.trackTitle, right.trackTitle)),
  };
}

function count(value: number): number {
  return Number.isFinite(value) ? Math.max(0, Math.floor(value)) : 0;
}
