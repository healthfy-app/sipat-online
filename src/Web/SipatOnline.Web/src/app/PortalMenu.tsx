import type { IdentitySession, TenantBranding } from '../api';
import type { PortalPlace } from './portalPlace';
import { PortalSidebar } from './PortalSidebar';
import { SidebarNav } from './SidebarNav';
import type { usePortalPlan } from './usePortalPlan';
import type { useSignOut } from './useSignOut';

type Props = {
  tenant: TenantBranding;
  session: IdentitySession;
  place: PortalPlace;
  plan: ReturnType<typeof usePortalPlan>;
  manages: boolean;
  administers: boolean;
  pathname: string;
  signOut: ReturnType<typeof useSignOut>;
};

/** The sidebar of who manages or operates. */
export function PortalMenu({ tenant, session, place, plan, manages, administers, pathname, signOut }: Props) {
  const { mine, isPlatformOperator, companyWorkspaceId, isPlatformCompanyContext, companyPages, editing } = place;
  const { capabilities, planSettled } = plan;
  const { isSigningOut, handleSignOut } = signOut;

  return (
    <PortalSidebar tenant={tenant} session={session} capabilities={capabilities} isPlatformOperator={isPlatformOperator}
      isPlatformCompanyContext={isPlatformCompanyContext} administers={administers} mine={mine} isSigningOut={isSigningOut} onSignOut={handleSignOut} hidden={editing}>
      {/* the same links serve the desktop sidebar and the phone menu */}
      <SidebarNav tenant={tenant} session={session} pathname={pathname} manages={manages} administers={administers} mine={mine}
        isPlatformOperator={isPlatformOperator} isPlatformCompanyContext={isPlatformCompanyContext} companyWorkspaceId={companyWorkspaceId}
        companyPages={companyPages} capabilities={capabilities} planSettled={planSettled} />
    </PortalSidebar>
  );
}
