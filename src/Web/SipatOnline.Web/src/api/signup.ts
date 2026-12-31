import { request, requestJson } from './http';
import { type Place, placeParams } from './people';
import { queryString, readPart, type Part, type PartAsked } from './query';

// ---------- Autocadastro: o link da empresa e a tela de login ----------

/** What a link asks of who signs up. */
export type SignupFieldRule = 'none' | 'optional' | 'required';
export interface SignupPlace { id: string; name: string }
export interface SignupUnit extends SignupPlace { sectors: SignupPlace[] }
/** The page of a link. A unit the link fixes comes alone in `units`, with its sectors unless the sector is fixed too. */
export interface SignupOpening {
  company: string; unit: SignupPlace | null; sector: SignupPlace | null; units: SignupUnit[];
  registration: SignupFieldRule; email: SignupFieldRule; phone: SignupFieldRule; picture: SignupFieldRule; rosterOnly: boolean;
}
export interface SignupForm {
  /** Drawn by the device: the same form sent twice is one person, and it is what the waiting screen asks with. */
  receipt: string;
  /** The key of the link; null is the login page's own way in. */
  key: string | null; name: string; registration: string | null; email: string | null; phone: string | null;
  unitId: string | null; sectorId: string | null; password: string; pictureBase64: string | null;
}
export type SignupStanding = 'pending' | 'approved' | 'refused';
export interface SignupReceipt { status: SignupStanding; login: string | null; name: string | null; unit: string | null; sector: string | null }

/** How one signs up in the company of this address, if at all: without a key, by the login page (`door`), or by a link (`links`). */
export interface SignupWays { available: boolean; door: boolean; links: boolean }
export function getSignupWays(): Promise<SignupWays> {
  return requestJson<SignupWays>('/api/signup/available');
}
/** The form of a link, by its key (it goes in the body: an address is written down in logs), or the login page's own, without one. */
export function openSignup(key: string | null): Promise<SignupOpening> {
  return requestJson<SignupOpening>('/api/signup/open', { method: 'POST', body: JSON.stringify(key === null ? { door: true } : { key }) });
}
export function sendSignup(form: SignupForm): Promise<SignupReceipt> {
  return requestJson<SignupReceipt>('/api/signup/register', { method: 'POST', body: JSON.stringify({ ...form, door: form.key === null }) });
}
export function getSignupStatus(receipt: string): Promise<SignupReceipt> {
  return requestJson<SignupReceipt>('/api/signup/status', { method: 'POST', body: JSON.stringify({ receipt }) });
}

export interface SignupLink {
  id: string; name: string;
  /** Null when it can no longer be shown: the link works, and changing its key shows a new one. */
  key: string | null;
  state: 'open' | 'closed' | 'expired' | 'full';
  unitId: string | null; sectorId: string | null; rosterOnly: boolean; maxPeople: number; usedCount: number; waiting: number;
  expiresAt: string; isOpen: boolean;
  registration: SignupFieldRule; email: SignupFieldRule; phone: SignupFieldRule; picture: SignupFieldRule; createdAt: string;
  /** How many gave a name and a registration that are not together on the HR list, since someone of the company last looked. */
  misses: number;
  /** Too many of them: the list lets nobody in by itself by this link, until someone looks. */
  guarded: boolean;
  /** Who is on the HR list is in at once, without anyone looking. Off unless the company turns it on. */
  instant: boolean;
  /** Whoever has the link is in at once, with the name, login and password they give. */
  direct: boolean;
}
export type SignupLinkChange = Pick<SignupLink, 'name' | 'unitId' | 'sectorId' | 'rosterOnly' | 'instant' | 'direct' | 'maxPeople' | 'expiresAt' | 'isOpen' | 'registration' | 'email' | 'phone' | 'picture'>;
/**
 * The door of the login page: who opens the company's address and has no access asks to come in from there, without a key,
 * and waits for a person. Every company has one, open until it says otherwise.
 */
export interface SignupDoor {
  /** Null while nobody used or changed it. */
  id: string | null;
  isOpen: boolean; rosterOnly: boolean;
  /** Who signs up by the login page is in at once. */
  direct: boolean;
  /** The form asks the unit and the sector, so whoever opens it sees their names. */
  askPlace: boolean;
  registration: SignupFieldRule; email: SignupFieldRule; phone: SignupFieldRule; picture: SignupFieldRule;
  waiting: number; usedCount: number;
  /** As many as may wait by it at the same time are waiting: nobody else asks until someone decides. */
  full: boolean;
}
export type SignupDoorChange = Pick<SignupDoor, 'isOpen' | 'rosterOnly' | 'askPlace' | 'registration' | 'email' | 'phone' | 'picture' | 'direct'>;
/** The HR list, the numbers of the company and the door of the login page are the administration's: a coordinator has none of them (`door` null). */
export interface SignupDesk {
  companyKey: string; companyName: string; logoReference: string | null; primaryColor: string; links: SignupLink[]; waiting: number; rosterTotal: number; rosterClaimed: number; people: number; maxPeople: number | null; door: SignupDoor | null;
}
/** What does not match what the company knows about who is waiting. */
export type SignupAlert = 'off_list' | 'other_name' | 'claimed' | 'taken' | 'same_name';
export interface SignupWaiting {
  id: string; name: string; registration: string | null; email: string | null; phone: string | null; unitId: string | null; unit: string | null;
  sectorId: string | null; sector: string | null; login: string; link: string; createdAt: string; picture: string | null; alerts: SignupAlert[];
  /** The name the HR list has for that registration, when it is another. */
  listName: string | null;
  /** Asked at the login page, without a key. */
  atLogin: boolean;
}
/** `clean`: who is on the HR list as they said. Without a list (`listed`) nobody is, and each one is looked at. */
export interface SignupQueue { items: SignupWaiting[]; total: number; clean: number; listed: boolean }
export interface SignupOutcome { done: number; left: { id: string; name: string; reason: string }[] }
export interface SignupRosterRow { row: number; name: string; registration: string; unit?: string; sector?: string }
export interface SignupRosterResult { added: number; updated: number; unchanged: number; alreadyIn: number; refused: { row: number; message: string }[] }
export interface SignupRosterLine { id: string; name: string; registration: string; unit: string | null; sector: string | null; claimedAt: string | null }
export interface SignupRosterPage { items: SignupRosterLine[]; total: number; claimed: number }

const signupDesk = '/api/admin/signup';
export function getSignupDesk(): Promise<SignupDesk> {
  return requestJson<SignupDesk>(signupDesk);
}
/** How many wait and when the last one came: a light question, asked every few seconds. */
export function getSignupWaiting(): Promise<{ waiting: number; latest: string | null }> {
  return requestJson<{ waiting: number; latest: string | null }>(`${signupDesk}/waiting`);
}
export function createSignupLink(link: SignupLinkChange): Promise<SignupLink> {
  return requestJson<SignupLink>(`${signupDesk}/links`, { method: 'POST', body: JSON.stringify(link) });
}
export function changeSignupLink(id: string, link: SignupLinkChange): Promise<SignupLink> {
  return requestJson<SignupLink>(`${signupDesk}/links/${id}`, { method: 'PUT', body: JSON.stringify(link) });
}
/** A new key for the link, the one the company wrote or, without one, drawn: the old one stops opening it at once. */
export function changeSignupKey(id: string, key?: string): Promise<SignupLink> {
  return requestJson<SignupLink>(`${signupDesk}/links/${id}/key`, key ? { method: 'POST', body: JSON.stringify({ key }) } : { method: 'POST' });
}
/** The wrong guesses were of the company's own people: the HR list lets in by itself again. */
export function trustSignupLink(id: string): Promise<SignupLink> {
  return requestJson<SignupLink>(`${signupDesk}/links/${id}/trust`, { method: 'POST' });
}
/** Who took a place of a link: in already (`personId`) or waiting. Without a name, the account is gone. */
export interface SignupLinkPerson { id: string; personId: string | null; person: string | null; login: string | null; waiting: boolean; signedUpAt: string }
export const listSignupLinkPeople = (linkId: string, part: PartAsked): Promise<Part<SignupLinkPerson>> =>
  readPart<SignupLinkPerson>(`${signupDesk}/links/${encodeURIComponent(linkId)}/people`, { ...part }, row => row.id);
export async function removeSignupLink(id: string): Promise<void> {
  await request(`${signupDesk}/links/${id}`, { method: 'DELETE' });
}
/** Opens or closes the door of the login page, and says what it asks. */
export function changeSignupDoor(door: SignupDoorChange): Promise<SignupDoor> {
  return requestJson<SignupDoor>(`${signupDesk}/door`, { method: 'PUT', body: JSON.stringify(door) });
}
export function listSignupRequests({ place, ...options }: { place?: Place; linkId?: string | null; q?: string; offset?: number } = {}): Promise<SignupQueue> {
  return requestJson<SignupQueue>(`${signupDesk}/requests${queryString({ ...placeParams(place), ...options })}`);
}
/** Everyone waiting with nothing against them, by one link or by any, for "Liberar todos". */
export function listCleanSignups(place?: Place, linkId?: string | null): Promise<{ ids: string[] }> {
  return requestJson<{ ids: string[] }>(`${signupDesk}/requests/clean${queryString({ ...placeParams(place), linkId })}`);
}
export function approveSignups(ids: string[], withoutPicture = false): Promise<SignupOutcome> {
  return requestJson<SignupOutcome>(`${signupDesk}/requests/approve`, { method: 'POST', body: JSON.stringify({ ids, withoutPicture }) });
}
export function refuseSignups(ids: string[]): Promise<SignupOutcome> {
  return requestJson<SignupOutcome>(`${signupDesk}/requests/refuse`, { method: 'POST', body: JSON.stringify({ ids }) });
}
/** "Não é da minha unidade": they are of no unit any more, and only the administration still sees them. */
export function signupsNotMine(ids: string[]): Promise<SignupOutcome> {
  return requestJson<SignupOutcome>(`${signupDesk}/requests/not-mine`, { method: 'POST', body: JSON.stringify({ ids }) });
}
export async function correctSignup(id: string, change: { name: string; registration: string | null; unitId: string | null; sectorId: string | null }): Promise<void> {
  await request(`${signupDesk}/requests/${id}`, { method: 'PUT', body: JSON.stringify(change) });
}
/** `missing`: only who has not come in yet or, false, only who has. */
export function listSignupRoster(options: { q?: string; missing?: boolean; offset?: number } = {}): Promise<SignupRosterPage> {
  return requestJson<SignupRosterPage>(`${signupDesk}/roster${queryString(options)}`);
}
export function addSignupRoster(rows: SignupRosterRow[], dryRun: boolean): Promise<SignupRosterResult> {
  return requestJson<SignupRosterResult>(`${signupDesk}/roster`, { method: 'POST', body: JSON.stringify({ dryRun, rows }) });
}
export async function removeSignupRosterLine(id: string): Promise<void> {
  await request(`${signupDesk}/roster/${id}`, { method: 'DELETE' });
}
export function clearSignupRoster(): Promise<{ removed: number }> {
  return requestJson<{ removed: number }>(`${signupDesk}/roster`, { method: 'DELETE' });
}
