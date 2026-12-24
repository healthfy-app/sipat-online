import { Suspense } from 'react';
import type { CompanyCapabilities, IdentitySession, TenantBranding } from '../api';
import { UnitMenu } from '@/trainings/audience/UnitMenu';
import { CompanyAdminNav, CompanyNav, OperationNav } from './lazyPages';

/** The links of the company's and of the operation's side bar: the same ones serve the desktop and the phone's menu. */
export function SidebarNav({ tenant, session, pathname, manages, administers, mine, isPlatformOperator, isPlatformCompanyContext, companyWorkspaceId, companyPages, capabilities, planSettled }: {
  tenant: TenantBranding;
  session: IdentitySession;
  pathname: string;
  manages: boolean;
  administers: boolean;
  mine: boolean;
  isPlatformOperator: boolean;
  isPlatformCompanyContext: boolean;
  companyWorkspaceId: string | null;
  companyPages: boolean;
  capabilities: CompanyCapabilities | null;
  planSettled: boolean;
}) {
  return (
    <Suspense fallback={null}>
      {/* the unit the company is looked at through: it sits above the menu it filters, in the side bar and in the phone's menu */}
      {/* inside a company the operation's menu shows the unit in the company's own card (see CompanyNav) */}
      {companyPages && !(isPlatformOperator && !isPlatformCompanyContext && companyWorkspaceId) && <UnitMenu manageHref={manages && pathname.startsWith('/admin') ? '/admin/cadastro' : undefined} />}
      {manages && (!isPlatformOperator || isPlatformCompanyContext) && <CompanyAdminNav administers={administers} capabilities={capabilities}
        learns={session.can.learn && !isPlatformCompanyContext} operation={isPlatformOperator} planSettled={planSettled} tenant={tenant}
        scope={!mine ? 'GESTÃO DA EMPRESA' : session.coordinates.length > 1 ? 'GESTÃO DAS UNIDADES' : 'GESTÃO DA UNIDADE'} />}
      {isPlatformOperator && !isPlatformCompanyContext && companyWorkspaceId && <CompanyNav companyId={companyWorkspaceId} />}
      {isPlatformOperator && !isPlatformCompanyContext && !companyWorkspaceId && <OperationNav />}
    </Suspense>
  );
}
