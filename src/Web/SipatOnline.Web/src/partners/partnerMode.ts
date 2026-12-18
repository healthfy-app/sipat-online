import { configureCompanyAdministration, setPartnerAddress, type IdentitySession } from '@/api';

/** Where the partner's manager keeps the company they went into, so a reload stays in it. */
export const partnerCompanyKey = 'sipat-partner-company';

/** A partner's manager: the server says it of the session. */
export const resells = (session: IdentitySession | null | undefined): boolean => session?.can.resell === true;

export { partnerActing } from '@/api';

/** An image or a video sends no header: the company goes in a cookie, read by the server for files only. */
function companyCookie(companyId: string | null): void {
  const secure = window.location.protocol === 'https:' ? '; Secure' : '';
  document.cookie = `sipat-company=${companyId ?? ''}; path=/api/admin; SameSite=Strict${secure}${companyId ? '' : '; Max-Age=0'}`;
}

/**
 * On the partner's address, the company its manager left open (or none), set before the session is read: inside it
 * the session administers the company (see getSession).
 */
export function restorePartnerCompany(): void {
  setPartnerAddress();
  const companyId = window.location.pathname.startsWith('/admin/') ? sessionStorage.getItem(partnerCompanyKey) : null;
  configureCompanyAdministration(companyId);
  companyCookie(companyId);
}

/** Into a company of the partner: the whole page loads again, painted as that company. */
export function enterPartnerCompany(companyId: string): void {
  sessionStorage.setItem(partnerCompanyKey, companyId);
  companyCookie(companyId);
  window.location.assign('/admin/dashboard');
}

/** Back to the partner's own panel, with the partner's look. */
export function leavePartnerCompany(): void {
  sessionStorage.removeItem(partnerCompanyKey);
  configureCompanyAdministration(null);
  companyCookie(null);
  window.location.assign('/parceiro');
}
