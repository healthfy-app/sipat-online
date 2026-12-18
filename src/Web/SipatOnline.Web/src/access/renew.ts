import { createCompanyRenewal } from '@/api';

/** "Fazer outra SIPAT": the server gives the checkout of the site for this very company, and the browser goes there. */
export async function startRenewal(): Promise<void> {
  const { url } = await createCompanyRenewal();
  window.location.assign(url);
}
