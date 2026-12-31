import { configureCompanyAdministration, getCompanyAdministrationId, type IdentitySession } from '../api';
import { partnerCompanyKey, resells } from '../partners/partnerPages';
import { linkedTraining } from '../trainings/trainingLink';

export const companyContextKey = 'sipat-company-administration';

/** The operation manages a company only while it is inside it; the people of a company are always inside theirs. */
const isInside = (session: IdentitySession): boolean => !session.can.operate || getCompanyAdministrationId() !== null;

/** Administrates the whole company. */
export function administersCompany(session: IdentitySession): boolean {
  return session.can.wholeCompany && isInside(session);
}

/** Administrates the company, or some units of it. */
export function managesCompany(session: IdentitySession): boolean {
  return session.can.manage && isInside(session);
}

/** The operation inside a company: it sees the trainings there as the company's people do. */
export function observesCompany(session: IdentitySession): boolean {
  return session.can.operate && managesCompany(session);
}

/** Only takes the trainings: administrates nothing, and is not of the operation. */
export function learnsOnly(session: IdentitySession): boolean {
  return session.can.learn && !managesCompany(session) && !session.can.operate;
}

export function clearCompanyAdministration(): void {
  configureCompanyAdministration(null);
  [companyContextKey, partnerCompanyKey].forEach(key => sessionStorage.removeItem(key));
}

export function getLandingPage(session: IdentitySession): string {
  // arrived by the link of a training: after signing in, straight to it
  if (session.can.learn && linkedTraining()) return '/learning';
  if (session.can.operate) return '/platform';
  // the partner's manager starts on the partner's panel; inside one of its companies, on the company's
  if (resells(session) && !getCompanyAdministrationId()) return '/parceiro';

  return managesCompany(session) || !session.can.learn ? '/admin/dashboard' : '/learning';
}
