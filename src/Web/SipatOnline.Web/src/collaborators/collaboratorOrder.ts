import type { CompanyRegistry, ParticipantProfile } from '@/api';
import { participantProgressStatuses, type ParticipantProgressSummary } from '@/dashboard/participantProgress';
import type { SortValue } from '@/components/ui/sort';

/** The columns the company's list of collaborators is put in order by. */
export type CollaboratorColumn = 'name' | 'unit' | 'sector' | 'status' | 'progress';

/** A name and a place start from A; the situation and the progress, from who went furthest. */
export const firstDirection = (key: CollaboratorColumn) => (key === 'status' || key === 'progress' ? 'descending' : 'ascending');

/** What a column puts a collaborator by; the unit and the sector by their names, which the registry has. */
export function collaboratorValue(key: CollaboratorColumn, profiles: ReadonlyMap<string, ParticipantProfile> | null, registry: CompanyRegistry | null) {
  const nameIn = (items: { id: string; name: string }[] | undefined, id: string | null | undefined) => items?.find(item => item.id === id)?.name;
  return (item: ParticipantProgressSummary): SortValue => {
    if (key === 'name') return item.participant.displayName;
    if (key === 'progress') return item.overallProgressPercentage;
    // finished is the furthest a person gets, and without access the least
    if (key === 'status') return -participantProgressStatuses.indexOf(item.status);
    const profile = profiles?.get(item.participant.id);
    return key === 'unit' ? nameIn(registry?.units, profile?.unitId) : nameIn(registry?.sectors, profile?.sectorId);
  };
}
