import { Fragment, useState, type ReactNode } from 'react';
import type { IdentitySession, TenantBranding } from '@/api';
import { CompanyDoorContext } from '@/companies/companyDoor';
import { cn } from '@/lib/utils';
import { SideGroup, SideLink } from '@/shell/SideLink';
import { management } from '@/shell/portalFrame';
import { SideFrame } from '@/shell/SideFrame';
import { partnerDoor } from './partnerMode';
import { partnerSections } from './partnerSections';

/** The partner's side menu: its sections, by group, under the portal's start. */
export function PartnerNav({ base = '/parceiro', seeing = false }: { base?: string; seeing?: boolean }) {
  return <>{partnerSections.filter(section => !seeing || !section.manages).map((section, index, shown) => <Fragment key={section.path}>
    {shown[index - 1]?.group !== section.group && <SideGroup>{section.group}</SideGroup>}
    <SideLink end={section.path === ''} icon={section.icon} to={`${base}${section.path}`}>{section.label}</SideLink>
  </Fragment>)}</>;
}

/**
 * The partner's own address, in the frame of every portal of the platform: its logo on top of the side menu, its
 * pages (its companies, what happens in them, its look), who is in with the way out, and the page beside it. A company
 * opened from any of its pages opens with the company's own menu (see CompanyDoor).
 */
export default function PartnerPortal({ tenant, session, onSignOut, children }: {
  tenant: TenantBranding;
  session: IdentitySession;
  onSignOut: () => Promise<void>;
  children: ReactNode;
}) {
  const [leaving, setLeaving] = useState(false);
  const signOut = () => { setLeaving(true); void onSignOut().finally(() => setLeaving(false)); };
  return (
    <CompanyDoorContext.Provider value={partnerDoor}>
      <div className={cn('portal-layout', management.layout)}>
        <div className={management.body}>
          <SideFrame closeOnLink home="/parceiro" links={<PartnerNav />} name={session.displayName} onSignOut={signOut}
            profile={false} role="Gestor · SIPAT Online" signingOut={leaving} tenant={tenant} />
          <section className={cn('portal-content', management.content)} id="app-content" tabIndex={-1}>{children}</section>
        </div>
      </div>
    </CompanyDoorContext.Provider>
  );
}
