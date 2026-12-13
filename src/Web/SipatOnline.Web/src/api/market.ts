import { request, requestJson } from './http';

/** Small has 20 to 99 people at work; medium, 100 to 499; unknown does not publish how many. */
export type MarketCompanySize = 'small' | 'medium' | 'unknown';

/** A company that could hold a SIPAT and is not a client: where it is, how to reach it, and where each thing was read. */
export interface MarketCompany {
  id: string; registeredAt: string; name: string; cityCode: number; size: MarketCompanySize;
  contact: string | null; source: string; sourceUrl: string | null; note: string | null; address: string | null;
}

export type MarketCompanyDraft = Omit<MarketCompany, 'id' | 'registeredAt'>;

/** How many companies of the market each city has: all the map needs to draw them. */
export function countMarketCompanies(): Promise<{ cityCode: number; count: number }[]> {
  return requestJson<{ cityCode: number; count: number }[]>('/api/platform/market-companies/cities');
}

/** What a page of the list is of: a city, a state (the first two digits of its cities' codes) or the country, and a part of the name. */
export interface MarketCompaniesQuery { state: number | null; city: number | null; search: string; skip: number }

export function listMarketCompanies({ state, city, search, skip }: MarketCompaniesQuery): Promise<{ total: number; items: MarketCompany[] }> {
  const query = new URLSearchParams({ skip: String(skip) });
  if (city) query.set('city', String(city)); else if (state) query.set('state', String(state));
  if (search) query.set('search', search);
  return requestJson<{ total: number; items: MarketCompany[] }>(`/api/platform/market-companies?${query}`);
}

export function registerMarketCompany(draft: MarketCompanyDraft): Promise<{ id: string }> {
  return requestJson<{ id: string }>('/api/platform/market-companies', { method: 'POST', body: JSON.stringify(draft) });
}

export async function removeMarketCompany(id: string): Promise<void> {
  await request(`/api/platform/market-companies/${id}`, { method: 'DELETE' });
}
