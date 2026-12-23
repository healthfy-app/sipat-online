import { requestJson } from './http';

// ---------- Pedidos de orçamento do site ----------

/** A quote made on the public site, with who asked for it (RAFA-0004). */
export interface QuoteRequestRow {
  id: string; requestedAt: string; name: string; email: string; company: string | null; cnpj: string | null;
  plan: string; people: number; value: number; number: string;
  /** "pdf": baixou o PDF; "email": pediu para enviar por e-mail. */
  /** `email-held`: asked by e-mail, and the site's limit held the e-mail back. */
  delivery: 'pdf' | 'email' | 'email-held';
  /** "planos": nos planos da página inicial; "compra": na tela de compra. */
  origin: 'planos' | 'compra';
}

/** The newest quotes of the site, up to the last 500, for the operation. */
export const listQuoteRequests = () => requestJson<QuoteRequestRow[]>('/api/platform/quote-requests');
