import { getCompanyAdministrationId, type IdentitySession } from '../api';
import { isCompanyPanelMode } from '../companies/companyContextMode';
import { isObserving } from '@/observer/observerPaths';

/** Where who administrates, or operates, is in the portal, by who is signed in and the address. */
export function portalPlace(session: IdentitySession, pathname: string, manages: boolean) {
  // a coordinator: everything of the company's pages is of their units, and of no other
  const mine = manages && !session.can.wholeCompany;
  const isPlatformOperator = session.can.operate;
  const companyWorkspaceId = /^\/platform\/companies\/([^/]+)/.exec(pathname)?.[1] ?? null;
  // inside the company workspace the operator keeps the workspace menu, even though the company is set for the calls to its admin routes
  const isPlatformCompanyContext = isCompanyPanelMode(isPlatformOperator, pathname, getCompanyAdministrationId());
  // the pages of one company (its administrator's, or the operation's while it looks at a company): they follow the unit chosen at the top.
  // The trainings the operation observes are of the whole company
  const companyPages = isPlatformOperator
    ? isPlatformCompanyContext ? pathname.startsWith('/admin') && !isObserving(pathname) : companyWorkspaceId !== null
    : manages && pathname.startsWith('/admin');
  const unitScopeCompany = isPlatformOperator ? (isPlatformCompanyContext ? getCompanyAdministrationId() : companyWorkspaceId) : null;
  // the course editor takes the whole screen
  const editing = /^\/platform\/courses\/[^/]+\/edit$/.test(pathname);

  return { mine, isPlatformOperator, companyWorkspaceId, isPlatformCompanyContext, companyPages, unitScopeCompany, editing };
}

export type PortalPlace = ReturnType<typeof portalPlace>;
