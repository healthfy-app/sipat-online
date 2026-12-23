import type { Client } from './quote';

/**
 * What the quote's dialog shows when it opens again: closing it, by a touch outside or by mistake, does not lose what the
 * buyer wrote there. A field the buyer wrote in stays as it was left; the others take what whoever opens it knows.
 */
export function reopened(kept: Client, given: Client, written: ReadonlySet<keyof Client>): Client {
  const of = (key: keyof Client) => (written.has(key) ? kept[key] : given[key] || kept[key]);
  return { company: of('company'), cnpj: of('cnpj'), name: of('name'), email: of('email') };
}
