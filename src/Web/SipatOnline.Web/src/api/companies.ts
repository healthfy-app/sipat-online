import { forCompany, request, requestJson } from './http';
import { type Place, placeParams } from './people';
import type { CompanyPlan } from './plans';
import { type PartAsked, readPart } from './query';
import { registryChanged } from './registry';
import type { CompanyLevel } from './session';

export interface PlatformCompany {
  id: string;
  key: string;
  name: string;
  createdAt: string;
  isActive: boolean;
}

export interface PlatformCompanyOverview extends PlatformCompany {
  plan: CompanyPlan;
  employeeCount: number;
  administratorCount: number;
  totalUserCount: number;
  /** The company's portal logo; absent when it has none. */
  logoReference?: string | null;
  /** How many participants the company may have, as it was sold; absent or null is no limit. */
  maxPeople?: number | null;
  /** The company has the 3D character on, as every company starts. */
  avatar3d?: boolean;
  /** The login page takes the signup of who has no login, as every company starts. */
  loginSignup?: boolean;
  /** A demonstration company: not a client, so it is out of the operation's numbers. */
  isDemo?: boolean;
  /** The IBGE code of the company's city; absent or null until the operation says where it is. */
  cityCode?: number | null;
  /** How to reach the company (e-mail, telephone, or both) and its street address, for the map. */
  contact?: string | null;
  address?: string | null;
  /** The partner (reseller) the company is under; absent or null: sold by SIPAT Online itself. */
  partnerId?: string | null;
  partnerName?: string | null;
  /** The last day the company is open (yyyy-MM-dd); absent or null is no term. */
  accessUntil?: string | null;
  /** How many times it was opened again: renewals bought on the site and not undone, and the operation's reopenings. */
  renewals?: number;
}

/** Where a company or one of its units is, as the operation says it on the map. */
export interface PlaceDraft { cityCode: number | null; contact: string | null; address: string | null }

export interface PlatformCompanyEmployee {
  id: string;
  loginIdentifier: string;
  displayName: string;
  isActive: boolean;
  progressPercentage: number;
  completedLessonCount: number;
  lessonCount: number;
  /** Where the person is; null when they are of no unit (or sector). */
  unitName?: string | null;
  sectorName?: string | null;
  unitId?: string | null;
  level?: CompanyLevel;
}

export interface PlatformCompanyEmployeePage {
  companyId: string;
  companyKey: string;
  companyName: string;
  items: PlatformCompanyEmployee[];
  offset: number;
  limit: number;
  totalCount: number;
}

export interface PlatformCompanyData {
  key: string;
  name: string;
  adminLoginIdentifier: string;
  adminDisplayName: string;
  adminPassword: string;
  plan?: CompanyPlan;
  maxPeople?: number | null;
  /** The last day the company is open (yyyy-MM-dd); null is no term. */
  accessUntil?: string | null;
}

export interface PlatformUserSummary {
  id: string;
  tenantId: string;
  tenantKey: string;
  tenantName: string;
  loginIdentifier: string;
  displayName: string;
  roles: string[];
  isActive: boolean;
  createdAt: string;
}

export interface PlatformUserProvisionData {
  tenantId: string;
  loginIdentifier: string;
  displayName: string;
  initialPassword: string;
  role: 'Participant' | 'ClientAdmin';
}

export function listPlatformCompanies(): Promise<PlatformCompany[]> {
  return requestJson<PlatformCompany[]>('/api/platform/companies');
}

export function getPlatformDashboard(): Promise<PlatformCompanyOverview[]> {
  return requestJson<PlatformCompanyOverview[]>('/api/platform/dashboard');
}

/** One company, as the operation's list shows it. A screen reads it through `companies/oneCompany`. */
export function getPlatformCompany(companyId: string): Promise<PlatformCompanyOverview> {
  return requestJson<PlatformCompanyOverview>(`/api/platform/companies/${encodeURIComponent(companyId)}`);
}

export interface PlatformEmployeeStatusChange { requested: number; changed: number }

/** The operator activates or deactivates participants of one company, one or many at a time. */
export async function changePlatformCompanyEmployeesStatus(companyId: string, userIds: string[], isActive: boolean): Promise<PlatformEmployeeStatusChange> {
  return registryChanged(await requestJson<PlatformEmployeeStatusChange>(`/api/platform/companies/${encodeURIComponent(companyId)}/employees/status`, {
    method: 'PUT', body: JSON.stringify({ userIds, isActive }),
  }));
}

/** The columns the operation's list of a company's people is put in order by, on the server. */
export type PlatformEmployeeColumn = 'progress' | 'name' | 'login' | 'unit' | 'level' | 'status';

export function getPlatformCompanyEmployees(
  companyId: string,
  options: { offset?: number; limit?: number; search?: string; includeInactive?: boolean; place?: Place; sort?: PlatformEmployeeColumn; descending?: boolean } = {},
): Promise<PlatformCompanyEmployeePage> {
  const query = new URLSearchParams({
    offset: String(options.offset ?? 0),
    limit: String(options.limit ?? 50),
  });
  if (options.search?.trim()) query.set('search', options.search.trim());
  if (options.includeInactive) query.set('includeInactive', 'true');
  for (const [name, value] of Object.entries(placeParams(options.place))) query.set(name, value);
  // unasked, the server brings who went furthest first
  if (options.sort) { query.set('sort', options.sort); query.set('descending', String(options.descending ?? false)); }
  return requestJson<PlatformCompanyEmployeePage>(
    `/api/platform/companies/${encodeURIComponent(companyId)}/employees?${query.toString()}`,
  );
}

/** Who has access in a company, for the operation: what its count of participants counts. */
export const listCompanyPeople = (companyId: string, part: PartAsked) =>
  readPart<PlatformCompanyEmployee>(`/api/platform/companies/${companyId}/employees`, { ...part }, person => person.id);

export function changeCompanyPlan(companyId: string, plan: CompanyPlan): Promise<{ plan: CompanyPlan }> {
  return requestJson<{ plan: CompanyPlan }>(`/api/platform/companies/${companyId}/plan`, { method: 'PUT', body: JSON.stringify({ plan }) });
}

/** The operator sets how many participants the company may have; null takes the limit away. */
export function changePeopleLimit(companyId: string, maxPeople: number | null): Promise<{ maxPeople: number | null }> {
  return requestJson<{ maxPeople: number | null }>(`/api/platform/companies/${companyId}/people-limit`, { method: 'PUT', body: JSON.stringify({ maxPeople }) });
}

/** The operator sets the room a company has for its own videos; null puts the standard back. */
export function changeVideoQuota(companyId: string, gigabytes: number | null): Promise<{ quotaBytes: number }> {
  return requestJson<{ quotaBytes: number }>(`/api/platform/companies/${companyId}/video-quota`, { method: 'PUT', body: JSON.stringify({ gigabytes }) });
}

/** The operator turns the 3D character of a company's people off or back on; off, each character stands still. */
export function changeCompanyAvatar3d(companyId: string, enabled: boolean): Promise<{ avatar3d: boolean }> {
  return requestJson<{ avatar3d: boolean }>(`/api/platform/companies/${companyId}/avatar-3d`, { method: 'PUT', body: JSON.stringify({ enabled }) });
}

/** The operator turns the signup of a company's login page off or back on; off, only a link with a key signs people up. */
export function changeCompanySignup(companyId: string, enabled: boolean): Promise<{ loginSignup: boolean }> {
  return requestJson<{ loginSignup: boolean }>(`/api/platform/companies/${companyId}/login-signup`, { method: 'PUT', body: JSON.stringify({ enabled }) });
}

/** The operator says whether a company is a demonstration. */
export function changeCompanyDemo(companyId: string, isDemo: boolean): Promise<{ isDemo: boolean }> {
  return requestJson<{ isDemo: boolean }>(`/api/platform/companies/${companyId}/demo`, { method: 'PUT', body: JSON.stringify({ isDemo }) });
}

/** The operator says where a company is and how to reach it, or takes it off the map with no city. */
export function changeCompanyCity(companyId: string, place: PlaceDraft): Promise<PlaceDraft> {
  return requestJson<PlaceDraft>(`/api/platform/companies/${companyId}/city`, { method: 'PUT', body: JSON.stringify(place) });
}

/** An active unit of a company and the city it is in, null until the operation says it. */
export interface UnitPlace extends PlaceDraft { id: string; companyId: string; name: string }

/** Every active unit of every company, for the operation's map. */
export function listUnitPlaces(): Promise<UnitPlace[]> {
  return requestJson<UnitPlace[]>('/api/platform/units');
}

/** The same for one unit. */
export function changeUnitCity(companyId: string, unitId: string, place: PlaceDraft): Promise<PlaceDraft> {
  return requestJson<PlaceDraft>(`/api/platform/companies/${companyId}/units/${unitId}/city`, { method: 'PUT', body: JSON.stringify(place) });
}

/** The operator turns a company off (its address stops answering) or back on. */
export function changeCompanyStatus(companyId: string, isActive: boolean): Promise<{ isActive: boolean }> {
  return requestJson<{ isActive: boolean }>(`/api/platform/companies/${companyId}/status`, { method: 'PUT', body: JSON.stringify({ isActive }) });
}

/** The operator sets the last day a company is open (yyyy-MM-dd), or takes the term away with null; the reason is kept in the history. */
export function changeCompanyAccess(companyId: string, accessUntil: string | null, reason?: string): Promise<{ accessUntil: string | null }> {
  return requestJson<{ accessUntil: string | null }>(`/api/platform/companies/${companyId}/access`, { method: 'PUT', body: JSON.stringify({ accessUntil, reason: reason?.trim() || undefined }) });
}

/** One time a company was opened again: a renewal bought on the site, or a closed company the operation opened. */
export interface CompanyRenewal { at: string; origin: 'site' | 'operation'; /** The last open day it gave (yyyy-MM-dd); null when the record does not say. */ until: string | null }

/** The times a company was opened again, newest first, and the latest changes of its last day ("old→new · origin"). */
export interface CompanyRenewals { renewals: CompanyRenewal[]; changes: { at: string; before: string | null; after: string | null; origin: string }[] }

/** For the operation: each renewal of the company and the latest changes of its last open day. */
export function getCompanyRenewals(companyId: string): Promise<CompanyRenewals> {
  return requestJson<CompanyRenewals>(`/api/platform/companies/${companyId}/renewals`);
}

/** What the company can do, and the plan that grants it. */
export interface CompanyCapabilities {
  customizeGrid: boolean; customBranding: boolean; customCertificate: boolean; quizzes: boolean; internalVideos: boolean;
  chat?: boolean; comments?: boolean; plan?: CompanyPlan | null;
  /** The last day the company is open (yyyy-MM-dd), or none; and whether that day has passed. Said by the server, never worked out here. */
  accessUntil?: string | null; closed?: boolean;
}

export function getCompanyCapabilities(): Promise<CompanyCapabilities> {
  return requestJson<CompanyCapabilities>('/api/admin/capabilities');
}

export function createPlatformCompany(data: PlatformCompanyData): Promise<PlatformCompany> {
  return requestJson<PlatformCompany>('/api/platform/companies', {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

export function createPlatformUser(data: PlatformUserProvisionData): Promise<PlatformUserSummary> {
  return requestJson<PlatformUserSummary>('/api/platform/users', {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

/** The administrator changes the registration (login) a collaborator signs in with. */
export function changeEmployeeLogin(userId: string, loginIdentifier: string): Promise<{ loginIdentifier: string }> {
  return requestJson<{ loginIdentifier: string }>(`/api/admin/users/${userId}/login`, { method: 'PUT', body: JSON.stringify({ loginIdentifier }) });
}

/** The administrator sets a new password for a collaborator; `companyId`: the company the operator is looking at. */
export async function resetEmployeePassword(userId: string, newPassword: string, companyId?: string): Promise<void> {
  await request(`/api/admin/users/${userId}/password`, { method: 'PUT', body: JSON.stringify({ newPassword }), headers: forCompany(companyId) });
}

/** The operator turns the prize draw at the end of each training on or off for a company. It starts off. */
export function changeCompanyDraw(companyId: string, enabled: boolean): Promise<{ draw: boolean }> {
  return requestJson<{ draw: boolean }>(`/api/platform/companies/${companyId}/draw`, { method: 'PUT', body: JSON.stringify({ enabled }) });
}

/** Every switch of a company, read in one answer for the operation's "Funcionalidades" page. */
export interface CompanyFeatures { companyId: string; plan: CompanyPlan; chat: boolean; help: boolean; comments: boolean; ranking: boolean; avatar3d: boolean; draw: boolean }
export function getCompanyFeatures(companyId: string): Promise<CompanyFeatures> {
  return requestJson<CompanyFeatures>(`/api/platform/companies/${companyId}/features`);
}

/** The administrator asks to renew: the address of the site's checkout, already tied to this company. Allowed even when the SIPAT is over. */
export function createCompanyRenewal(): Promise<{ url: string }> {
  return requestJson<{ url: string }>('/api/admin/renewals', { method: 'POST', body: '{}' });
}
