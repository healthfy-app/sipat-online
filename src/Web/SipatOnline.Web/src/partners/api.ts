import type { CompanyPlan, TenantAppearanceData, TenantBranding } from '@/api';
import { request, requestJson } from '@/api/http';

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
}

/** The partner's panel: its name, its numbers and one card per company. */
export interface PartnerPanel {
  partnerId: string;
  name: string;
  companies: number;
  people: number;
  trainingsRunning: number;
  cards: PartnerCompanyCard[];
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
}

export interface PartnerManagerDraft { login: string; name: string; password: string }
export interface PartnerDraft { key: string; name: string; cnpj: string; manager: PartnerManagerDraft }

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

export const addPartnerManager = (partnerId: string, manager: PartnerManagerDraft): Promise<{ id: string }> =>
  requestJson<{ id: string }>(`/api/platform/partners/${partnerId}/managers`, { method: 'POST', body: JSON.stringify(manager) });

/** Puts the company under the partner (or under none). */
export async function linkCompanyToPartner(companyId: string, partnerId: string | null): Promise<void> {
  await request(`/api/platform/companies/${companyId}/partner`, partnerId ? { method: 'PUT', body: JSON.stringify({ partnerId }) } : { method: 'DELETE' });
}
