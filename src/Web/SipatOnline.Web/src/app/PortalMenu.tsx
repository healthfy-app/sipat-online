import type { IdentitySession, TenantBranding } from '../api';
import { LearnerSidebar } from './LearnerSidebar';
import type { PortalPlace } from './portalPlace';
import { PortalSidebar } from './PortalSidebar';
import { SidebarNav } from './SidebarNav';
import type { useLearningSummary } from './useLearningSummary';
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
  learningSummary: ReturnType<typeof useLearningSummary>[0];
  signOut: ReturnType<typeof useSignOut>;
};

/** The menu of who the person is: the learner's, or the sidebar of who manages or operates. */
export function PortalMenu({ tenant, session, place, plan, manages, administers, pathname, learningSummary, signOut }: Props) {
  const { isLearnerOnly, mine, isPlatformOperator, companyWorkspaceId, isPlatformCompanyContext, companyPages, editing } = place;
  const { capabilities, planSettled } = plan;
  const { isSigningOut, handleSignOut } = signOut;

  if (isLearnerOnly) {
    // "Meus treinamentos" holds the list, the page of a training and the page of one of its days
    const inTrainings = /^\/learning(\/(treinamentos|tracks)\/.*)?$/.test(pathname);
    return <LearnerSidebar tenant={tenant} inTrainings={inTrainings} learningSummary={learningSummary} isSigningOut={isSigningOut} onSignOut={handleSignOut} />;
  }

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
