import { forCompany, json, request, requestJson } from './http';
import { type MovedCoordinator, type Place, type TeamMember, placeQuery } from './people';
import { readPart, type Part, type PartAsked } from './query';

/** What is asked for in place of a unit: the people who are of none. */
export const NO_UNIT = 'none';
/** A unit, how many people with access it has, and who coordinates it. */
export interface TeamUnit { id: string; name: string; isActive: boolean; people: number; coordinators: TeamMember[] }

/** `peopleCount`: the collaborators with access that are in it. */
export interface RegistryItem { id: string; name: string; isActive: boolean; peopleCount: number }
/** A sector that exists inside a unit (the HR of Minas), and how many people of that unit are in it. */
export interface UnitSector { unitId: string; sectorId: string; peopleCount: number }
export interface CompanyRegistry {
  units: RegistryItem[]; sectors: RegistryItem[]; unitSectors?: UnitSector[]; maxPeople?: number | null;
  /** The collaborators with access, and how many of them are of no unit (none, while the company has no unit in use). */
  people?: number; unplaced?: number;
  /** Who coordinates each unit; only for who reaches the whole company. */
  coordinators?: { unitId: string; userId: string; name: string }[] | null;
}
export type RegistryKind = 'units' | 'sectors';

export function getCompanyRegistry(companyId?: string): Promise<CompanyRegistry> {
  return requestJson<CompanyRegistry>('/api/admin/registry', { headers: forCompany(companyId) });
}

/** Which people: of a unit, of a sector, of a sector of a unit or, with nothing said, everyone of the company. */
export interface PeoplePlace { unitId?: string; sectorId?: string }
export interface RegistryPerson { id: string; person: string; login: string; unit: string | null; sector: string | null }
/** The people `peopleCount` counts: the collaborators with access that are in the place. */
export const listRegistryPeople = ({ unitId, sectorId }: PeoplePlace, part: PartAsked): Promise<Part<RegistryPerson>> =>
  readPart<SentPerson>('/api/admin/registry/people', { unitId, sectorId, ...part }, row => row.personId);
type SentPerson = Omit<RegistryPerson, 'id'> & { personId: string };

/** Said by whatever adds, renames or puts away a unit, or moves who is in them, so the switcher at the top follows without a reload. */
export const registryChangedEvent = 'sipat:registry-changed';
/** Tells the switcher at the top that the units, or who is in them, changed (see trainings/unitScope). */
export const registryChanged = <T,>(value: T): T => { try { window.dispatchEvent(new Event(registryChangedEvent)); } catch { /* no window: nothing to tell */ } return value; };

export async function addRegistryItems(kind: RegistryKind, names: string[]): Promise<CompanyRegistry> {
  return registryChanged(await requestJson<CompanyRegistry>(`/api/admin/registry/${kind}`, { method: 'POST', body: JSON.stringify({ names }) }));
}

export async function updateRegistryItem(kind: RegistryKind, id: string, change: { name?: string; isActive?: boolean }): Promise<RegistryItem> {
  return registryChanged(await requestJson<RegistryItem>(`/api/admin/registry/${kind}/${id}`, { method: 'PUT', body: JSON.stringify(change) }));
}

/** Makes sectors inside a unit; a name the company already has is that same sector, brought into the unit. */
export async function addUnitSectors(unitId: string, names: string[]): Promise<CompanyRegistry> {
  return registryChanged(await requestJson<CompanyRegistry>(`/api/admin/registry/units/${unitId}/sectors`, { method: 'POST', body: JSON.stringify({ names }) }));
}
/** Takes a sector out of a unit (refused while someone of the unit is in it); it stays in the company's list. */
export async function removeUnitSector(unitId: string, sectorId: string): Promise<CompanyRegistry> {
  return registryChanged(await requestJson<CompanyRegistry>(`/api/admin/registry/units/${unitId}/sectors/${sectorId}`, { method: 'DELETE' }));
}

/** Takes a unit or sector off the list: deleted when nobody uses it, only put away (`deleted: false`) when in use. */
export async function removeRegistryItem(kind: RegistryKind, id: string): Promise<{ deleted: boolean }> {
  return registryChanged(await requestJson<{ deleted: boolean }>(`/api/admin/registry/${kind}/${id}`, { method: 'DELETE' }));
}

/**
 * One group a training is for: a unit (`sectorId` null: all of it), a sector of a unit, or (`unitId` null) a sector in
 * every unit. A training with no group is for the whole company.
 */
export interface AudienceTarget { unitId: string | null; sectorId: string | null }
export interface TrainingAudience { targets: AudienceTarget[] }
const tidyAudience = (audience: Partial<TrainingAudience> | null | undefined): TrainingAudience => ({
  targets: (audience?.targets ?? []).map(target => ({ unitId: target.unitId ?? null, sectorId: target.sectorId ?? null })),
});
export async function getTrainingAudience(sipatId: string): Promise<TrainingAudience> {
  return tidyAudience(await requestJson<TrainingAudience>(`/api/admin/sipats/${sipatId}/audience`));
}
export async function saveTrainingAudience(sipatId: string, audience: TrainingAudience): Promise<TrainingAudience> {
  return tidyAudience(await requestJson<TrainingAudience>(`/api/admin/sipats/${sipatId}/audience`, { method: 'PUT', body: JSON.stringify(audience) }));
}
/** How many active participants an audience reaches, and how many it leaves out only for having no unit or sector. */
export function countAudience(audience: TrainingAudience): Promise<{ receiving: number; leftOutUnplaced: number }> {
  return requestJson<{ receiving: number; leftOutUnplaced: number }>('/api/admin/registry/audience-count', { method: 'POST', body: JSON.stringify(audience) });
}
/** The people `countAudience` counts, by name: the ones it reaches, or the ones it leaves out only for having no unit or sector. */
export const listAudiencePeople = (targets: readonly AudienceTarget[], leftOut: boolean, part: PartAsked): Promise<Part<RegistryPerson>> =>
  readPart<SentPerson>('/api/admin/registry/audience-people', { leftOut, ...part }, row => row.personId, { method: 'POST', body: JSON.stringify({ targets }) });

export interface ParticipantProfile {
  id: string; registrationNumber: string | null; email: string | null; phone: string | null; unitId: string | null; sectorId: string | null;
  /** After the unit of someone who coordinates others was changed: the coordination did not change by itself. */
  moved?: MovedCoordinator | null;
}
export type ProfileChange = Omit<ParticipantProfile, 'id' | 'moved'>;

export function listParticipantProfiles(place?: Place): Promise<ParticipantProfile[]> {
  return requestJson<ParticipantProfile[]>(`/api/admin/users/participants/profiles${placeQuery(place, true)}`);
}

export async function saveParticipantProfile(userId: string, data: ProfileChange): Promise<ParticipantProfile> {
  return registryChanged(await requestJson<ParticipantProfile>(`/api/admin/users/${userId}/profile`, { method: 'PUT', body: JSON.stringify(data) }));
}

// ---------- Perfil de cada pessoa ----------

/** Who is signed in, as their own profile page shows it; what the company did not fill in is null. */
export interface MyProfile {
  name: string; login: string; registration: string | null; email: string | null; phone: string | null; unit: string | null; sector: string | null;
  company: string | null; picture: string | null;
  /** The character they made in Editar avatar, by its name (learning/buddy/look.ts), if any. */
  avatar?: string | null;
  /** The units they coordinate. */
  coordinates?: string[];
}
export const getMyProfile = (): Promise<MyProfile> => requestJson<MyProfile>('/api/profile');
export const saveProfilePicture = (pictureBase64: string): Promise<{ picture: string }> =>
  requestJson<{ picture: string }>('/api/profile/picture', json('PUT', { pictureBase64 }));
export const removeProfilePicture = (): Promise<unknown> => request('/api/profile/picture', { method: 'DELETE' });
