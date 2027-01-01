import { adminCompany, forCompany, json, request, requestJson } from './http';
import type { LearningExperience } from './learning';
import { NO_UNIT, type TeamUnit, registryChanged } from './registry';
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

/** What a person made of a game, in the day of training it was in; no title when the game left the library. */
export interface OutcomeGame { trackId: string; title: string | null; outcome: 'completed' | 'skipped'; stars: number; score: number; recordedAt: string }
export interface ParticipantOutcomes {
  completedActivities: number; skippedActivities: number;
  games: OutcomeGame[];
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

export function listParticipants(offset = 0, limit = 100, place?: Place, companyId?: string): Promise<ParticipantAccountPage> {
  return requestJson<ParticipantAccountPage>(
    `/api/admin/users/participants?offset=${offset}&limit=${limit}${placeQuery(place, false)}`,
    companyId ? { headers: forCompany(companyId) } : undefined,
  );
}

export async function listAllParticipants(place?: Place): Promise<ParticipantAccount[]> {
  const participants: ParticipantAccount[] = [];
  let offset = 0;
  let totalCount = 1;
  // every page of the company the list was asked for, even if the operation moves to another meanwhile
  const company = adminCompany() ?? undefined;

  // 1000 a page: a company of 5000 is 5 calls, not 50 in a row
  while (offset < totalCount) {
    const page = await listParticipants(offset, 1000, place, company);
    participants.push(...page.items);
    totalCount = page.totalCount;
    if (page.items.length === 0) break;
    offset += page.items.length;
  }

  return participants;
}

/** Someone of the company's administration, or who coordinates a unit of it. */
export interface TeamMember { id: string; name: string; login: string; isActive: boolean; unitId: string | null; unitName: string | null; picture: string | null }
/** One level that was given or taken: when, by whom, whose, and of which unit. */
export interface TeamEvent { at: string; what: 'admin.given' | 'admin.removed' | 'unit.given' | 'unit.removed'; by: string; whose: string; unit: string | null }
/** Who takes care of the company and of each unit of it; `appoints`: whoever asks chooses the administrators (the operation, or the partner's manager). */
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

export interface LearningParticipantReport {
  participantId: string;
  loginIdentifier: string;
  displayName: string;
  tracks: LearningExperience[];
}

/** `companyId`: whose they are, for the operation outside the company. */
export function getLearningParticipantReport(participantId: string, companyId?: string): Promise<LearningParticipantReport> {
  return requestJson<LearningParticipantReport>(`/api/admin/learning/participants/${participantId}/report`, { headers: forCompany(companyId) });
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
/** Someone who changed unit and coordinates some that is not the one they are of now. */
export interface MovedCoordinator { id: string; name: string; unitId: string | null; unitName: string | null; coordinates: CoordinatedUnit[] }

/** What moving people did: how many moved, the days of trainings they received and lost, and the trainings received. */
export interface PlacementResult { changed: number; added: number; removed: number; receivedTrainings: string[]; coordinators?: MovedCoordinator[] | null }
/** Moves many collaborators to one unit or sector at once; a null `valueId` takes them out of it. */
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
/** Who administers the company takes down a picture that should not be there. */
export const removePictureOf = (userId: string): Promise<unknown> => request(`/api/admin/profile/pictures/${userId}`, { method: 'DELETE' });
export const saveAvatar = (look: string): Promise<{ avatar: string }> =>
  requestJson<{ avatar: string }>('/api/profile/avatar', json('PUT', { look }));
export const getMyDataPdf = async (): Promise<Blob> => (await request('/api/privacy/my-data.pdf')).blob();
