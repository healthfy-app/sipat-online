import { registryChanged } from './companies';
import { forCompany, json, request, requestJson } from './http';
import type { LearningExperience } from './learning';
import type { AccountPower, CompanyLevel, CoordinatedUnit } from './session';

export interface ParticipantAccount {
  id: string;
  loginIdentifier: string;
  displayName: string;
  isActive: boolean;
  /** What they are in the company, and what whoever is signed in may do about them; the lists say it. */
  level?: CompanyLevel | null;
  power?: AccountPower | null;
}

export interface ParticipantAccountPage {
  offset: number;
  limit: number;
  totalCount: number;
  items: ParticipantAccount[];
}

export interface CreateParticipantData {
  loginIdentifier: string;
  displayName: string;
  initialPassword: string;
  role: 'Participant';
}

export interface ParticipantOutcomes {
  completedActivities: number; skippedActivities: number;
  certificates: { id: string; eventTitle: string; issuedAt: string; isDemonstration: boolean }[];
}
export function getParticipantOutcomes(participantId: string, companyId?: string): Promise<ParticipantOutcomes> {
  return requestJson(companyId
    ? `/api/platform/companies/${companyId}/learning/participants/${participantId}/outcomes`
    : `/api/admin/learning/participants/${participantId}/outcomes`);
}

export interface LearningParticipantProgress {
  participantId: string;
  loginIdentifier: string;
  displayName: string;
  trackId: string;
  trackTitle: string;
  assignedAt: string;
  lessonCount: number;
  completedLessonCount: number;
  progressPercentage: number;
  isCompleted: boolean;
  watchedMilliseconds?: number;
  completedAt?: string | null;
  lastAccessedAt?: string | null;
  /** The training the day belongs to. */
  sipatEventId?: string | null;
  sipatTitle?: string | null;
  sipatStartsAt?: string | null;
  sipatEndsAt?: string | null;
  sipatStatus?: string | null;
  /** Where the day comes in the training, from 1. */
  dayPosition?: number | null;
  /** The date the day opens on ("2026-12-07"), in a training whose days open each on its own. */
  opensOn?: string | null;
}

/** What is asked for in place of a unit: the people who are of none. */
export const NO_UNIT = 'none';
/** Which people of the company: the ones of a unit (its id), the ones of none (`NO_UNIT`), or everyone (null). */
export type Place = string | null;
/** The place as the server's routes take it: `unitId`, or `unplaced`. */
export const placeParams = (place: Place | undefined): { unitId?: string; unplaced?: string } =>
  (place === NO_UNIT ? { unplaced: 'true' } : place ? { unitId: place } : {});
/** The server sends only the people of the place (what was chosen at the top of the company's pages). */
export const placeQuery = (place: Place | undefined, first: boolean) => {
  const text = new URLSearchParams(placeParams(place)).toString();
  return text ? `${first ? '?' : '&'}${text}` : '';
};

export function listParticipants(offset = 0, limit = 100, place?: Place): Promise<ParticipantAccountPage> {
  return requestJson<ParticipantAccountPage>(
    `/api/admin/users/participants?offset=${offset}&limit=${limit}${placeQuery(place, false)}`,
  );
}

export async function listAllParticipants(place?: Place): Promise<ParticipantAccount[]> {
  const participants: ParticipantAccount[] = [];
  let offset = 0;
  let totalCount = 1;

  // 1000 a page: a company of 5000 is 5 calls, not 50 in a row
  while (offset < totalCount) {
    const page = await (place ? listParticipants(offset, 1000, place) : listParticipants(offset, 1000));
    participants.push(...page.items);
    totalCount = page.totalCount;
    if (page.items.length === 0) break;
    offset += page.items.length;
  }

  return participants;
}

/** Someone of the company's administration, or who coordinates a unit of it. */
export interface TeamMember { id: string; name: string; login: string; isActive: boolean; unitId: string | null; unitName: string | null; picture: string | null }
/** A unit, how many people with access it has, and who coordinates it. */
export interface TeamUnit { id: string; name: string; isActive: boolean; people: number; coordinators: TeamMember[] }
/** One level that was given or taken: when, by whom, whose, and of which unit. */
export interface TeamEvent { at: string; what: 'admin.given' | 'admin.removed' | 'unit.given' | 'unit.removed'; by: string; whose: string; unit: string | null }
/** Who takes care of the company and of each unit of it; `appoints`: whoever asks chooses the administrators (the operation). */
export interface CompanyTeam { administrators: TeamMember[]; units: TeamUnit[]; history: TeamEvent[]; appoints: boolean }
export function getCompanyTeam(): Promise<CompanyTeam> {
  return requestJson<CompanyTeam>('/api/admin/team');
}
/** The units someone coordinates, in place of the ones they had; none takes the coordination from them. */
export async function setCoordination(userId: string, unitIds: string[]): Promise<{ userId: string; units: CoordinatedUnit[] }> {
  return registryChanged(await requestJson<{ userId: string; units: CoordinatedUnit[] }>(`/api/admin/users/${userId}/coordination`, { method: 'PUT', body: JSON.stringify({ unitIds }) }));
}
/** Units given to many at once, on top of what each already coordinates; with `own`, each one the unit they are of. Who cannot is left out, with the reason. */
export async function delegateCoordination(data: { userIds: string[]; unitIds?: string[]; own?: boolean }): Promise<{ delegated: number; kept: { id: string; name: string; reason: string }[] }> {
  return registryChanged(await requestJson<{ delegated: number; kept: { id: string; name: string; reason: string }[] }>('/api/admin/users/coordination', { method: 'POST', body: JSON.stringify(data) }));
}

export function createParticipant(data: CreateParticipantData): Promise<ParticipantAccount> {
  return requestJson<ParticipantAccount>('/api/admin/users', {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

export interface LearningParticipantReport {
  participantId: string;
  loginIdentifier: string;
  displayName: string;
  tracks: LearningExperience[];
}

export function getLearningParticipantReport(participantId: string): Promise<LearningParticipantReport> {
  return requestJson<LearningParticipantReport>(`/api/admin/learning/participants/${participantId}/report`);
}

/** The administrator corrects the name of a collaborator of the company. */
export function renameUser(userId: string, displayName: string): Promise<ParticipantAccount> {
  return requestJson<ParticipantAccount>(`/api/admin/users/${userId}/display-name`, {
    method: 'PUT',
    body: JSON.stringify({ displayName }),
  });
}

export async function changeUserStatus(userId: string, isActive: boolean): Promise<ParticipantAccount> {
  return registryChanged(await requestJson<ParticipantAccount>(`/api/admin/users/${userId}/status`, {
    method: 'PUT',
    body: JSON.stringify({ isActive }),
  }));
}

/** The collaborator starts administrating the company, with the same account. On the operation's pages, of the company in the address. */
export async function promoteToAdministrator(userId: string): Promise<void> {
  await request(`/api/admin/users/${userId}/administrator`, { method: 'PUT', body: '{}' });
}

export async function removeAdministrator(userId: string): Promise<void> {
  await request(`/api/admin/users/${userId}/administrator`, { method: 'DELETE' });
}

/** Who was deleted for good, and who could not be, with the reason. */
export interface DeletedUsers { deleted: number; kept: { id: string; name: string; reason: string }[] }

export async function deleteUsers(userIds: string[]): Promise<DeletedUsers> {
  return registryChanged(await requestJson<DeletedUsers>('/api/admin/users/delete', { method: 'POST', body: JSON.stringify({ userIds }) }));
}

/** `peopleCount`: the collaborators with access that are in it. */
export interface RegistryItem { id: string; name: string; isActive: boolean; peopleCount: number }
export interface ProfileRules {
  requireRegistration: boolean; requireEmail: boolean; requirePhone: boolean; requireUnit: boolean; requireSector: boolean;
}
/** A sector that exists inside a unit (the HR of Minas), and how many people of that unit are in it. */
export interface UnitSector { unitId: string; sectorId: string; peopleCount: number }
export interface CompanyRegistry {
  units: RegistryItem[]; sectors: RegistryItem[]; rules: ProfileRules; unitSectors?: UnitSector[]; maxPeople?: number | null;
  /** The collaborators with access, and how many of them are of no unit (none, while the company has no unit in use). */
  people?: number; unplaced?: number;
  /** Who coordinates each unit; only for who reaches the whole company. */
  coordinators?: { unitId: string; userId: string; name: string }[] | null;
}
export type RegistryKind = 'units' | 'sectors';

export function getCompanyRegistry(companyId?: string): Promise<CompanyRegistry> {
  return requestJson<CompanyRegistry>('/api/admin/registry', { headers: forCompany(companyId) });
}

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

export function saveProfileRules(rules: ProfileRules): Promise<ProfileRules> {
  return requestJson<ProfileRules>('/api/admin/registry/rules', { method: 'PUT', body: JSON.stringify(rules) });
}

export interface ParticipantProfile {
  id: string; registrationNumber: string | null; email: string | null; phone: string | null; unitId: string | null; sectorId: string | null;
  /** After the unit of someone who coordinates others was changed: the coordination did not change by itself. */
  moved?: MovedCoordinator | null;
}
export type ProfileChange = Omit<ParticipantProfile, 'id' | 'moved'>;
/** Someone who changed unit and coordinates some that is not the one they are of now. */
export interface MovedCoordinator { id: string; name: string; unitId: string | null; unitName: string | null; coordinates: CoordinatedUnit[] }

export function listParticipantProfiles(place?: Place): Promise<ParticipantProfile[]> {
  return requestJson<ParticipantProfile[]>(`/api/admin/users/participants/profiles${placeQuery(place, true)}`);
}

export async function saveParticipantProfile(userId: string, data: ProfileChange): Promise<ParticipantProfile> {
  return registryChanged(await requestJson<ParticipantProfile>(`/api/admin/users/${userId}/profile`, { method: 'PUT', body: JSON.stringify(data) }));
}

/** Moves many collaborators to one unit or sector at once; a null `valueId` takes them out of it. */
/** What moving people did: how many moved, the days of trainings they received and lost, and the trainings received. */
export interface PlacementResult { changed: number; added: number; removed: number; receivedTrainings: string[]; coordinators?: MovedCoordinator[] | null }
export async function changePlacement(userIds: string[], field: 'unit' | 'sector', valueId: string | null): Promise<PlacementResult> {
  return registryChanged(await requestJson<PlacementResult>('/api/admin/users/placement', { method: 'PUT', body: JSON.stringify({ userIds, field, valueId }) }));
}

export interface ImportRow {
  row: number; name?: string | null; login?: string | null; registrationNumber?: string | null; email?: string | null;
  phone?: string | null; unit?: string | null; sector?: string | null; password?: string | null;
}
export interface ImportResult {
  created: number; updated: number; unchanged: number;
  rejected: { row: number; login: string | null; message: string }[];
  credentials: { row: number; name: string; login: string }[];
  /** Units and sectors the sheet brings that the company did not have: the import adds them. */
  newUnits?: string[] | null; newSectors?: string[] | null;
  /** How many of the accepted people are left without a unit, in a company that has units. */
  unplaced?: number;
  /** Of the people who already existed, how many get the password of the sheet (it was not theirs). */
  passwordsChanged?: number;
}

/**
 * Reads the HR sheet on the server; with `dryRun` nothing is written. With `createOnly` (the form of one person) a line that
 * names someone who already exists is refused instead of updating them. `defaultUnitId`: where whoever is left without a unit goes.
 */
export async function importParticipants(dryRun: boolean, rows: ImportRow[], options?: { createOnly?: boolean; companyId?: string; defaultUnitId?: string | null }): Promise<ImportResult> {
  const result = await requestJson<ImportResult>('/api/admin/users/import', {
    method: 'POST',
    body: JSON.stringify({ dryRun, rows, createOnly: options?.createOnly ?? false, ...(options?.defaultUnitId ? { defaultUnitId: options.defaultUnitId } : {}) }),
    headers: forCompany(options?.companyId),
  });
  return dryRun ? result : registryChanged(result);
}

// ---------- Perfil de cada pessoa ----------

/** Who is signed in, as their own profile page shows it; what the company did not fill in is null. */
export interface MyProfile {
  name: string; login: string; registration: string | null; email: string | null; phone: string | null; unit: string | null; sector: string | null;
  company: string | null; picture: string | null;
  /** The character they chose in Editar avatar, if any. */
  avatar?: string | null;
  /** The units they coordinate. */
  coordinates?: string[];
}
export const getMyProfile = (): Promise<MyProfile> => requestJson<MyProfile>('/api/profile');
/** Who administers the company takes down a picture that should not be there. */
export const removePictureOf = (userId: string): Promise<unknown> => request(`/api/admin/profile/pictures/${userId}`, { method: 'DELETE' });
export const saveProfilePicture = (pictureBase64: string): Promise<{ picture: string }> =>
  requestJson<{ picture: string }>('/api/profile/picture', json('PUT', { pictureBase64 }));
export const removeProfilePicture = (): Promise<unknown> => request('/api/profile/picture', { method: 'DELETE' });
export const saveAvatar = (look: string): Promise<{ avatar: string }> =>
  requestJson<{ avatar: string }>('/api/profile/avatar', json('PUT', { look }));
export const getMyDataPdf = async (): Promise<Blob> => (await request('/api/privacy/my-data.pdf')).blob();
