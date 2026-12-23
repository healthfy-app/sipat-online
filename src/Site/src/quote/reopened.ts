import type { Client } from './quote';

/**
 * What the quote's dialog shows when it opens again: closing it, by a touch outside or by mistake, does not lose what the
 * buyer wrote there. What whoever opens it knows, such as the CNPJ and the name in the checkout, comes before.
 */
export function reopened(kept: Client, given: Client): Client {
  // a company name kept from the dialog does not go beside another CNPJ
  const company = given.company || (given.cnpj && given.cnpj !== kept.cnpj ? '' : kept.company);
  return { company, cnpj: given.cnpj || kept.cnpj, name: given.name || kept.name, email: given.email || kept.email };
}
