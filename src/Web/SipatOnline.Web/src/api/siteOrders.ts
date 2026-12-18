import type { KnownCompany } from './entries';
import { requestJson } from './http';

// ---------- Compras do site ----------

/** A purchase made on the public site, from the order to the company it opened. */
export interface SiteOrderRow {
  id: string; number: string; createdAt: string;
  status: 'Pending' | 'Paid' | 'Active' | 'Refunded';
  plan: string; people: number; value: number;
  company: string; cnpj: string; key: string; name: string; email: string; phone: string;
  method: 'Pix' | 'Card' | 'Boleto';
  paidAt: string | null; companyId: string | null;
  /** The operation let the company in, paid or not. */
  letIn: boolean;
  /** The operation has not let it in: with it paid, the buyer did not get the link to create the password. */
  keptOut: boolean;
  /** When its boleto falls due (yyyy-MM-dd); null without one. */
  dueOn: string | null;
  /** Another SIPAT of a company that exists. */
  renewal: boolean;
  /** The company that already has this CNPJ; the operation may join the order to it. */
  knownCompany: KnownCompany | null;
}

/** The newest orders of the site, up to the last 500, for the operation. */
export const listSiteOrders = () => requestJson<SiteOrderRow[]>('/api/platform/site-orders');
