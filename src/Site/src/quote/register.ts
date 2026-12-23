import type { Quote } from './quote';

/** The platform's door for the site's quotes; the nginx in front of the site passes it to the API. */
const path = '/api/site/quote-requests';

/** `held`: the quote arrived, but the e-mail to the visitor did not leave. */
export interface Registered { ok: boolean; held?: boolean; detail?: string }

/**
 * Tells SIPAT Online who made this quote: the name, the e-mail, the company, the plan, the people and the value, and
 * whether it left as the file or as an e-mail (Rafael Palma, 11/12/2026: RAFA-0004). The platform keeps it, lists it
 * for the operation and e-mails it; asked by e-mail, the platform also sends the quote to the buyer's own address, with
 * the PDF attached. It never holds a download back: it goes alongside, survives the page closing (keepalive), and a platform that does not answer
 * (the site alone, on this computer) costs the visitor nothing. The answer says whether the platform took it, and in
 * what words it refused, which the dialog tells the buyer only when they are waiting for the e-mail.
 */
export function register(quote: Quote, delivery: 'pdf' | 'email', origin: 'planos' | 'compra') {
  const { client } = quote;
  const body = JSON.stringify({
    name: client.name.trim(),
    email: client.email.trim(),
    company: client.company.trim(),
    cnpj: client.cnpj.trim(),
    plan: quote.plan,
    people: quote.top,
    value: quote.value,
    number: quote.number,
    delivery,
    origin,
  });
  return fetch(path, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body, keepalive: true }).then(
    async (response): Promise<Registered> => {
      const said = await response.json().catch(() => null) as { detail?: string; emailed?: boolean } | null;
      return response.ok ? { ok: true, held: delivery === 'email' && said?.emailed === false } : { ok: false, detail: said?.detail };
    },
    (): Registered => ({ ok: false }));
}
