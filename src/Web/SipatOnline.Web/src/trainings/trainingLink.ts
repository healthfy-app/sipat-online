import { getCompanyAdministrationId, getPlatformDashboard, partnerActing } from '@/api';
import { companyAddress } from '@/companies/CompanyAddress';
import { askCompanyAddress } from '@/companies/insideCompanyAddress';

/**
 * The link of a training, to hand to the people who will take it: the company's own address, straight on that
 * training. It carries no password: whoever opens it signs in with the login the company gave them, and lands there.
 */

/** Set when the session started from a link, until the participant was taken to what the link asked for. */
const linkArrivalKey = 'sipat:link-arrival';

const read = (key: string) => { try { return sessionStorage.getItem(key); } catch { return null; } };
const write = (key: string, value: string | null) => {
  try { if (value === null) sessionStorage.removeItem(key); else sessionStorage.setItem(key, value); } catch { /* no storage: the link opens the list */ }
};

/**
 * On arriving by a link (before signing in, usually): remembers which training it asked for, so that after the login
 * the participant lands on its page instead of on the list.
 */
export function rememberLinkedTraining(location: Pick<Location, 'pathname' | 'search'> = window.location): void {
  if (location.pathname !== '/learning') return;
  const id = new URLSearchParams(location.search).get('treinamento');
  if (!id) return;
  write(linkArrivalKey, id);
}

/** The training a link asked for in this session, if the participant was not taken to it yet. */
export function linkedTraining(): string | null {
  return read(linkArrivalKey);
}

/** The participant is on what the link asked for (or was told it is not theirs): the link is done. */
export function clearLinkedTraining(): void {
  write(linkArrivalKey, null);
}

/**
 * The link of a training. The company's administrator is already at the company's address; the operation, inside a
 * company (`/platform/companies/{id}/…`), builds it from the company's key.
 */
export async function trainingLink(sipatId: string, basePath: string, operator: boolean): Promise<string> {
  let origin = window.location.origin;
  // on the operation's address the link is always the company's: inside a company (/platform/companies/{id}/…) or
  // after "Entrar como administrador" (/admin/…, the company set for the calls). The operation's address has no
  // participant sign-in, so a link on it sends people to the operators' login.
  const onOperationAddress = /^ops\./.test(window.location.hostname);
  if (operator || onOperationAddress) {
    const companyId = (basePath.startsWith('/platform/companies/') ? basePath.split('/')[3] : null) ?? getCompanyAdministrationId();
    if (!companyId) throw new Error('Não encontrei a empresa deste treinamento.');
    const company = (await getPlatformDashboard()).find(item => item.id === companyId);
    if (!company) throw new Error('Não encontrei o endereço desta empresa.');
    origin = companyAddress(company.key);
  } else if (partnerActing()) {
    // the partner's manager, inside the company, is on the partner's address
    origin = await askCompanyAddress();
  }
  return `${origin}/learning?treinamento=${sipatId}`;
}

/** Copies the link; gives it back so the page can show it when the clipboard is not available. */
export async function copyTrainingLink(sipatId: string, basePath: string, operator: boolean): Promise<{ link: string; copied: boolean }> {
  const link = await trainingLink(sipatId, basePath, operator);
  try {
    await navigator.clipboard.writeText(link);
    return { link, copied: true };
  } catch {
    return { link, copied: false };
  }
}
