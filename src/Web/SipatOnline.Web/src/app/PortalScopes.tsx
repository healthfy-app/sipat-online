import { Suspense, type ReactNode } from 'react';
import { isInsideCompany, type IdentitySession, type TenantBranding } from '../api';
import { PlanProvider } from '../plans/PlanContext';
import { UnitScopeProvider } from '@/trainings/audience/unitScope';
import { ChatWidget } from './learnerLazyPages';
import type { PortalPlace } from './portalPlace';
import type { usePortalPlan } from './usePortalPlan';

type Props = {
  tenant: TenantBranding;
  session: IdentitySession;
  place: PortalPlace;
  plan: ReturnType<typeof usePortalPlan>;
  manages: boolean;
  pathname: string;
  children: ReactNode;
};

/** What every page of the management's portal stands on: the company's plan, the unit chosen at the top and the chat. */
export function PortalScopes({ tenant, session, place, plan, manages, pathname, children }: Props) {
  const { mine, isPlatformOperator, companyWorkspaceId, isPlatformCompanyContext, companyPages, unitScopeCompany } = place;
  const { capabilities, planSettled } = plan;
  return (
    // the operation's own pages are held by no plan, not even while they look at one company
    <PlanProvider buys={!mine} operator={isPlatformOperator} capabilities={isPlatformOperator && !isPlatformCompanyContext ? null : capabilities} companyName={tenant.tenantName} settled={planSettled || !manages}>
    <UnitScopeProvider companyId={isPlatformOperator && !isPlatformCompanyContext ? companyWorkspaceId ?? undefined : undefined} enabled={companyPages} mine={mine}
      reaches={mine ? session.coordinates.map(unit => unit.id).join() : undefined} scopeKey={unitScopeCompany ? `company:${unitScopeCompany}` : tenant.tenantKey}>
    {/* the chat: for the people of a company, and for the operation while it is inside one */}
    {(!isPlatformOperator || isInsideCompany()) && <Suspense fallback={null}><ChatWidget aboveBottomBar={false} key={isPlatformOperator ? pathname.split('/').slice(0, 4).join('/') : 'company'} /></Suspense>}
    {children}
    </UnitScopeProvider>
    </PlanProvider>
  );
}
