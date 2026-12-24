import type { ReactNode } from 'react';
import type { CompanyCapabilities, IdentitySession, TenantBranding } from '../api';
import PlanMedal from '@/companies/plan/PlanMedal';
import { SideFrame } from '../shell/SideFrame';
import { getLandingPage } from './companyAccess';

/** The side bar of who administrates a company or runs the operation; on a phone, a button that opens it as a menu. */
export function PortalSidebar({ tenant, session, capabilities, isPlatformOperator, isPlatformCompanyContext, administers, mine, isSigningOut, onSignOut, hidden, children }: {
  tenant: TenantBranding;
  session: IdentitySession;
  capabilities: CompanyCapabilities | null;
  isPlatformOperator: boolean;
  isPlatformCompanyContext: boolean;
  administers: boolean;
  mine: boolean;
  isSigningOut: boolean;
  onSignOut: () => Promise<void>;
  /** Kept out of the way (the course editor takes the whole screen). */
  hidden: boolean;
  /** The links, shown in the bar and in the phone's menu. */
  children: ReactNode;
}) {
  return (
    <SideFrame
      hidden={hidden}
      // inside a company's panel the logo is that company's: it leads to its overview, not out of it
      home={isPlatformCompanyContext ? '/admin/dashboard' : getLandingPage(session)}
      links={children}
      medal={capabilities?.plan && (!isPlatformOperator || isPlatformCompanyContext) && <PlanMedal plan={capabilities.plan} />}
      name={session.displayName}
      onSignOut={onSignOut}
      profile={!isPlatformOperator}
      role={isPlatformOperator ? isPlatformCompanyContext ? 'Operação, nesta empresa' : 'Operação SIPAT Online' : administers ? 'Administrador' : mine ? 'Coordenador' : 'Portal da empresa'}
      signingOut={isSigningOut}
      tenant={tenant}
    />
  );
}
