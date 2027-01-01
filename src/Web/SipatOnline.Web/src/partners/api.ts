import type { CompanyPlan, PartAsked, TenantAppearanceData, TenantBranding } from '@/api';
import { request, requestJson } from '@/api/http';
import { readPart } from '@/api/query';

/** One company of the partner, as its card shows it. */
export interface PartnerCompanyCard {
  id: string;
  key: string;
  name: string;
  logoReference: string | null;
  plan: CompanyPlan;
  people: number;
  maxPeople: number | null;
  currentTraining: string | null;
  currentTrainingStartsAt: string | null;
  currentTrainingEndsAt: string | null;
  isActive: boolean;
  /** The partner's own demonstration company: free, to show the platform to whoever it sells to. */
  isDemo?: boolean;
}

/** One bracket of people of the partner's table: for each plan, smallest first, the site's price and the partner's. */
export interface PartnerPriceRow { people: number; site: number[]; resale: number[] }

/** The partner's panel: its name, its numbers and one card per company. */
export interface PartnerPanel {
  partnerId: string;
  name: string;
  companies: number;
  people: number;
  cards: PartnerCompanyCard[];
  /** When the partner started with SIPAT Online. */
  since?: string | null;
  prices?: PartnerPriceRow[] | null;
}

/** A partner on the operation's list. */
export interface PartnerOverview {
  id: string;
  key: string;
  name: string;
  cnpj: string | null;
  logoReference: string | null;
  isActive: boolean;
  companies: number;
  people: number;
  managers: number;
  createdAt: string;
  /** It asked on the site to be a partner and waits, turned off, for the operation's answer. */
  awaitingApproval?: boolean;
  contact?: string | null;
  managerName?: string | null;
  managerLogin?: string | null;
}

interface PartnerManagerDraft { login: string; name: string; password: string }
interface PartnerDraft { key: string; name: string; cnpj: string; manager: PartnerManagerDraft }

/**
 * The panel of the partner whose address this is; `seeAs`, the operation seeing it as that partner sees it. The
 * header goes only on this read: the server refuses it on anything else.
 */
export const getPartnerPanel = (seeAs?: string): Promise<PartnerPanel> =>
  requestJson<PartnerPanel>('/api/partner/panel', { cache: 'no-store', headers: seeAs ? { 'X-Sipat-Partner': seeAs } : undefined });

/** The partner's own look: colours, logo and cover of its address. */
export const savePartnerIdentity = (data: TenantAppearanceData): Promise<TenantBranding> =>
  requestJson<TenantBranding>('/api/partner/identity', { method: 'PUT', body: JSON.stringify(data) });

export const listPartners = (): Promise<PartnerOverview[]> => requestJson<PartnerOverview[]>('/api/platform/partners');

export const createPartner = (draft: PartnerDraft): Promise<{ id: string }> =>
  requestJson<{ id: string }>('/api/platform/partners', { method: 'POST', body: JSON.stringify(draft) });

/** Who manages the partner: the ones its line on the list counts. */
export const listPartnerManagers = (partnerId: string): Promise<{ name: string; login: string; email: string | null }[]> =>
  requestJson(`/api/platform/partners/${partnerId}/managers`);

export const addPartnerManager = (partnerId: string, manager: PartnerManagerDraft): Promise<{ id: string }> =>
  requestJson<{ id: string }>(`/api/platform/partners/${partnerId}/managers`, { method: 'POST', body: JSON.stringify(manager) });

/** The operation's answer to a partner that asked on the site: approved (its portal opens) or not. */
export async function decidePartner(partnerId: string, approve: boolean): Promise<void> {
  await request(`/api/platform/partners/${partnerId}/approval`, { method: 'POST', body: JSON.stringify({ approve }) });
}

/** The partner's demonstration company, opened by its manager: one, free, in the fullest plan. */
export const openPartnerDemo = (draft: { name: string; key: string }): Promise<{ id: string }> =>
  requestJson<{ id: string }>('/api/partner/demo', { method: 'POST', body: JSON.stringify(draft) });

/** The site's checkout for a new company of the partner, at the partner's table: asked by its manager, good for a short while. */
export const partnerPurchasePage = (): Promise<{ url: string }> => requestJson<{ url: string }>('/api/partner/purchases', { method: 'POST' });

/** Puts the company under the partner (or under none). */
export async function linkCompanyToPartner(companyId: string, partnerId: string | null): Promise<void> {
  await request(`/api/platform/companies/${companyId}/partner`, partnerId ? { method: 'PUT', body: JSON.stringify({ partnerId }) } : { method: 'DELETE' });
}

/** A published training of a partner's company, with who received it and who finished it. */
export interface PartnerTrainingLine {
  companyId: string; companyName: string; logoReference: string | null; trainingId: string; title: string;
  startsAt: string; endsAt: string; received: number; finished: number;
}

/** Someone who received a training of a partner's company, and when they finished it, if they did. */
interface PartnerTrainingPerson { personId: string; person: string | null; login: string | null; unit: string | null; finishedAt: string | null }

/** The people one of the two numbers of a training counts: who finished it, or everyone who received it. */
export const listPartnerTrainingPeople = (trainingId: string, finished: boolean, part: PartAsked) =>
  readPart<PartnerTrainingPerson>(`/api/partner/trainings/${trainingId}/people`, { finished, ...part }, row => row.personId);

/** Someone of a partner's company. */
interface PartnerPerson {
  id: string; name: string; login: string; companyId: string; companyName: string; unit: string | null; administrator: boolean; isActive: boolean;
}

export interface PartnerPeoplePage { total: number; page: number; pageSize: number; items: PartnerPerson[] }

/** The trainings of the partner's companies (the operation seeing as the partner names it on its own, see seeAsPartner). */
export const getPartnerTrainings = (): Promise<PartnerTrainingLine[]> => requestJson<PartnerTrainingLine[]>('/api/partner/trainings', { cache: 'no-store' });

/** The people of the partner's companies, a page at a time; `page` starts at 0, as the lists' foot counts it. */
/** The columns the partner's list of people is put in order by, on the server. */
export type PartnerPeopleColumn = 'name' | 'unit' | 'status';

export function getPartnerPeople(filter: { companyId: string; search: string; page: number; size: number; sort?: PartnerPeopleColumn; descending?: boolean }): Promise<PartnerPeoplePage> {
  const query = new URLSearchParams({ page: String(filter.page + 1), size: String(filter.size) });
  if (filter.companyId) query.set('companyId', filter.companyId);
  if (filter.search.trim()) query.set('q', filter.search.trim());
  if (filter.sort) { query.set('sort', filter.sort); query.set('descending', String(filter.descending ?? false)); }
  return requestJson<PartnerPeoplePage>(`/api/partner/people?${query}`, { cache: 'no-store' });
}
