import type { EntryRow } from './entries';
import { requestJson } from './http';

// ---------- Compras do site ----------

export interface SiteOrderPage { items: EntryRow[]; offset: number; limit: number; totalCount: number }

/**
 * A page of the orders of the site, the newest first, for the operation. `year` is the one the finance counts the sale on;
 * `search` looks in the company, the buyer, the number of the order, the CNPJ and the telephone.
 */
export function listSiteOrders({ offset, limit, search, status, year }: {
  offset: number; limit: number; search?: string; status?: EntryRow['status']; year?: number;
}) {
  const query = new URLSearchParams({ offset: String(offset), limit: String(limit) });
  if (search) query.set('search', search);
  if (status) query.set('status', status);
  if (year) query.set('year', String(year));
  return requestJson<SiteOrderPage>(`/api/platform/site-orders?${query}`);
}
