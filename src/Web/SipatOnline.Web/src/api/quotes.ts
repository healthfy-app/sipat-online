import { requestJson } from './http';

// ---------- Pedidos de orçamento do site ----------

/** A quote made on the public site, with who asked for it (RAFA-0004). */
export interface QuoteRequestRow {
  id: string; requestedAt: string; name: string; email: string; company: string | null; cnpj: string | null;
  plan: string; people: number; value: number; number: string;
  /** `pdf`: downloaded; `email`: asked by e-mail; `email-held`: asked by e-mail, and it did not leave (the site's limit, or the mail server). */
  delivery: 'pdf' | 'email' | 'email-held';
  /** "planos": nos planos da página inicial; "compra": na tela de compra. */
  origin: 'planos' | 'compra';
}

/** A page of the quotes, and what the screen says of all the ones the search finds. */
export interface QuoteRequestPage {
  items: QuoteRequestRow[]; offset: number; limit: number; totalCount: number;
  /** How many were made in the last seven days. */
  lastWeek: number;
  /** How many people they are for, added up. */
  people: number;
}

/** The newest quotes of the site first, for the operation; `search` looks in the name, the e-mail, the company, the number and the CNPJ. */
/** The columns the list of quotes is put in order by, on the server. */
export type QuoteColumn = 'when' | 'name' | 'company' | 'plan' | 'value' | 'delivery';

export function listQuoteRequests({ offset, limit, search, sort, descending }: { offset: number; limit: number; search?: string; sort?: QuoteColumn; descending?: boolean }) {
  const query = new URLSearchParams({ offset: String(offset), limit: String(limit) });
  if (search) query.set('search', search);
  if (sort) { query.set('sort', sort); query.set('descending', String(descending ?? false)); }
  return requestJson<QuoteRequestPage>(`/api/platform/quote-requests?${query}`);
}
