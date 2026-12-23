import type { Client } from './quote';

/**
 * What the quote's dialog shows when it opens again: closing it, by a touch outside or by mistake, does not lose what the
 * buyer wrote there. Only what changed where it is opened from since the time before (`before`), such as another CNPJ in
 * the checkout, takes the place of what the dialog had.
 */
export function reopened(kept: Client, given: Client, before: Client): Client {
  const changed = (key: keyof Client) => given[key] !== '' && given[key] !== before[key];
  const of = (key: keyof Client) => (changed(key) ? given[key] : kept[key]);
  // a company name kept from the dialog does not go beside another CNPJ
  const company = changed('cnpj') && given.cnpj !== kept.cnpj ? given.company : of('company');
  return { company, cnpj: of('cnpj'), name: of('name'), email: of('email') };
}
