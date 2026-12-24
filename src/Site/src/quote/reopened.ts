import type { Client } from './quote';

/**
 * What the quote's dialog shows when it opens again: closing it, by a touch outside or by mistake, does not lose what the
 * buyer wrote there. Only what changed where it is opened from since the time before (`before`), such as another CNPJ in
 * the checkout, takes the place of what the dialog had. `written` says which fields were typed in the dialog itself.
 */
export function reopened(kept: Client, given: Client, before: Client, written: ReadonlySet<keyof Client>): Client {
  const changed = (key: keyof Client) => given[key] !== '' && given[key] !== before[key];
  const of = (key: keyof Client) => (changed(key) ? given[key] : kept[key]);

  // a company name and a CNPJ of two companies are never put side by side
  const another = changed('cnpj') && given.cnpj !== kept.cnpj;
  // the CNPJ was erased there and another company written: the one in the dialog was of the company before
  const renamed = changed('company') && !given.cnpj && (before.cnpj !== '' || !written.has('cnpj'));
  // a company name that changed there with the same CNPJ may be the Receita answering late: what was typed here stays
  const company = another || renamed || (changed('company') && !written.has('company')) ? given.company : kept.company;

  return { company, cnpj: renamed ? '' : of('cnpj'), name: of('name'), email: of('email') };
}
