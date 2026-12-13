import { request, requestJson } from './http';

/** Small has 20 to 99 people at work; medium, 100 to 499; unknown does not publish how many. */
export type MarketCompanySize = 'small' | 'medium' | 'unknown';

/** A company that could hold a SIPAT and is not a client: where it is, how to reach it, and where each thing was read. */
export interface MarketCompany {
  id: string; registeredAt: string; name: string; cityCode: number; size: MarketCompanySize;
  contact: string | null; source: string; sourceUrl: string | null; note: string | null; address: string | null;
  /** What the company registry says: the CNAE code as a number, the capital in whole reais, the year it opened. */
  activity?: number | null; capital?: number | null; openedIn?: number | null;
  /** How many people work there, once the operation learned it: no public list says it. */
  employees?: number | null;
}

export type MarketCompanyDraft = Omit<MarketCompany, 'id' | 'registeredAt'>;

export type MarketSector = 'food' | 'clothing' | 'wood' | 'chemistry' | 'minerals' | 'metal' | 'machines' | 'otherIndustry' | 'construction' | 'transport' | 'waste';

/** Which companies to show, on the map and in the list; what is left out lets every one through. */
export interface MarketFilter {
  sector?: MarketSector; peopleFrom?: number; peopleTo?: number; peopleUnknown?: boolean; capitalFrom?: number; capitalTo?: number; openedUntil?: number;
  channel?: 'email' | 'whatsapp'; letters?: 'none' | 'written' | 'waiting';
}

const add = (query: URLSearchParams, filter: MarketFilter) => {
  for (const [name, value] of Object.entries(filter)) if (value !== undefined && value !== false) query.set(name, String(value));
  return query;
};

/** How many companies of the market each city has: all the map needs to draw them. */
export function countMarketCompanies(filter: MarketFilter): Promise<{ cityCode: number; count: number }[]> {
  return requestJson<{ cityCode: number; count: number }[]>(`/api/platform/market-companies/cities?${add(new URLSearchParams(), filter)}`);
}

/** What a page of the list is of: a city, a state (the first two digits of its cities' codes) or the country, and a part of the name. */
export interface MarketCompaniesQuery { state: number | null; city: number | null; search: string; skip: number; order: 'name' | 'capital'; filter: MarketFilter }

export function listMarketCompanies({ state, city, search, skip, order, filter }: MarketCompaniesQuery): Promise<{ total: number; items: MarketCompany[] }> {
  const query = add(new URLSearchParams({ skip: String(skip), order }), filter);
  if (city) query.set('city', String(city)); else if (state) query.set('state', String(state));
  if (search) query.set('search', search);
  return requestJson<{ total: number; items: MarketCompany[] }>(`/api/platform/market-companies?${query}`);
}

export function registerMarketCompany(draft: MarketCompanyDraft): Promise<{ id: string }> {
  return requestJson<{ id: string }>('/api/platform/market-companies', { method: 'POST', body: JSON.stringify(draft) });
}

/** No number takes the one written before away. */
export async function changeMarketEmployees(id: string, employees: number | null): Promise<void> {
  await request(`/api/platform/market-companies/${id}/employees`, { method: 'PUT', body: JSON.stringify({ employees }) });
}

export async function removeMarketCompany(id: string): Promise<void> {
  await request(`/api/platform/market-companies/${id}`, { method: 'DELETE' });
}
