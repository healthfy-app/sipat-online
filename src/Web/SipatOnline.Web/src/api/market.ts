import { request, requestJson } from './http';

/** Small has 20 to 99 people at work; medium, 100 to 499; unknown does not publish how many. */
export type MarketCompanySize = 'small' | 'medium' | 'unknown';

/** A company that could hold a SIPAT and is not a client: where it is, how to reach it, and where each thing was read. */
export interface MarketCompany {
  id: string; registeredAt: string; name: string; cityCode: number; size: MarketCompanySize;
  contact: string | null; source: string; sourceUrl: string | null; note: string | null;
}

export type MarketCompanyDraft = Omit<MarketCompany, 'id' | 'registeredAt'>;

export function listMarketCompanies(): Promise<MarketCompany[]> {
  return requestJson<MarketCompany[]>('/api/platform/market-companies');
}

export function registerMarketCompany(draft: MarketCompanyDraft): Promise<{ id: string }> {
  return requestJson<{ id: string }>('/api/platform/market-companies', { method: 'POST', body: JSON.stringify(draft) });
}

export async function removeMarketCompany(id: string): Promise<void> {
  await request(`/api/platform/market-companies/${id}`, { method: 'DELETE' });
}
