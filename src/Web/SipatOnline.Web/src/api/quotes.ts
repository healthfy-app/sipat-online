import { requestJson } from './http';
import { queryString, type PartAsked } from './query';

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
  items: QuoteRequestRow[]; offset: number; limit: number;
  /** How many the list has: all of them, or only the ones of the last seven days. */
  totalCount: number;
  /** How many the search finds, whatever the list shows. */
  all: number;
  /** How many were made in the last seven days. */
  lastWeek: number;
  /** How many people they are for, added up. */
  people: number;
}

/** The columns the list of quotes is put in order by, on the server. */
export type QuoteColumn = 'when' | 'name' | 'company' | 'plan' | 'value' | 'delivery';

/**
 * The newest quotes of the site first, for the operation; `search` looks in the name, the e-mail, the company, the number
 * and the CNPJ, and `recent` leaves only the ones of the last seven days.
 */
export const listQuoteRequests = (asked: PartAsked & { sort?: QuoteColumn; recent?: boolean }) =>
  requestJson<QuoteRequestPage>(`/api/platform/quote-requests${queryString({ ...asked })}`);
