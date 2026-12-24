import type { EntryRow } from './entries';
import { requestJson } from './http';

// ---------- Compras do site ----------

/** The newest orders of the site, up to the last 500, for the operation. */
export const listSiteOrders = () => requestJson<EntryRow[]>('/api/platform/site-orders');
